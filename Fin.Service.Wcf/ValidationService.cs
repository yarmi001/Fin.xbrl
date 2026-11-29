using System;
using System.Collections.Concurrent;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Fin.Contracts.Dto;
using Fin.Contracts.Services;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Core.Models;
using Fin.Validation.Engine;

namespace Fin.Service.Wcf
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class ValidationService : IValidationService
    {
        private readonly Func<IUnitOfWork> _uowFactory;
        private readonly ILogger _logger;
        private readonly ConcurrentDictionary<long, ValidationResultDto> _results =
            new ConcurrentDictionary<long, ValidationResultDto>();

        public ValidationService(Func<IUnitOfWork> uowFactory, ILogger logger)
        {
            _uowFactory = uowFactory ?? throw new ArgumentNullException(nameof(uowFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<JobAcceptedDto> EnqueueValidationAsync(long reportId)
        {
            SecurityHelper.EnsureRole(SecurityHelper.ValidatorsGroup);

            try
            {
                var jobId = Guid.NewGuid();
                using (var uow = _uowFactory())
                {
                    var job = new BuildJob
                    {
                        JobId = jobId,
                        ReportId = reportId,
                        JobType = "Validate",
                        Status = BuildJobStatus.Pending,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = SecurityHelper.CurrentUserName()
                    };
                    await uow.BuildJobs.InsertAsync(job, CancellationToken.None).ConfigureAwait(false);
                    await uow.Reports.UpdateStatusAsync(reportId, ReportStatus.Validating, CancellationToken.None)
                        .ConfigureAwait(false);
                }

                var captureJobId = jobId;
                var captureReportId = reportId;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using (var uow = _uowFactory())
                        {
                            await uow.BuildJobs.TryMarkRunningAsync(captureJobId, Environment.MachineName, CancellationToken.None)
                                .ConfigureAwait(false);

                            var engine = new ValidationEngine(uow.Reports, uow.ValidationRules, _logger);
                            var result = await engine.ValidateAsync(captureReportId, captureJobId, CancellationToken.None)
                                .ConfigureAwait(false);

                            if (result.IsSuccess)
                            {
                                _results[captureReportId] = DtoMapper.ToDto(result.Value);
                                var status = result.Value.IsValid ? ReportStatus.Validated : ReportStatus.Invalid;
                                await uow.Reports.UpdateStatusAsync(captureReportId, status, CancellationToken.None)
                                    .ConfigureAwait(false);
                                await uow.BuildJobs.MarkFinishedAsync(captureJobId, BuildJobStatus.Succeeded, null, CancellationToken.None)
                                    .ConfigureAwait(false);
                            }
                            else
                            {
                                var message = result.Error != null ? result.Error.Message : "Validation failed.";
                                _results[captureReportId] = new ValidationResultDto
                                {
                                    IsValid = false,
                                    Findings = new[]
                                    {
                                        new ValidationFindingDto
                                        {
                                            RuleCode = "ENGINE",
                                            Message = message,
                                            Severity = ValidationSeverity.Error.ToString()
                                        }
                                    }
                                };
                                await uow.BuildJobs.MarkFinishedAsync(captureJobId, BuildJobStatus.Failed, message, CancellationToken.None)
                                    .ConfigureAwait(false);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Error("Background validation failed for report " + captureReportId, ex);
                        try
                        {
                            using (var uow = _uowFactory())
                            {
                                await uow.BuildJobs.MarkFinishedAsync(captureJobId, BuildJobStatus.Failed, ex.Message, CancellationToken.None)
                                    .ConfigureAwait(false);
                            }
                        }
                        catch (Exception markEx)
                        {
                            _logger.Error("Failed to mark validation job failed", markEx);
                        }
                    }
                });

                return new JobAcceptedDto { JobId = jobId, ReportId = reportId };
            }
            catch (FaultException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("EnqueueValidationAsync failed", ex);
                throw new FaultException(ex.Message);
            }
        }

        public Task<ValidationResultDto> GetValidationResultAsync(long reportId)
        {
            SecurityHelper.EnsureRole(SecurityHelper.ViewersGroup);

            ValidationResultDto dto;
            if (_results.TryGetValue(reportId, out dto))
            {
                return Task.FromResult(dto);
            }

            return Task.FromResult(new ValidationResultDto
            {
                IsValid = false,
                Findings = new[]
                {
                    new ValidationFindingDto
                    {
                        RuleCode = "PENDING",
                        Message = "No validation result available for report " + reportId + ".",
                        Severity = ValidationSeverity.Info.ToString()
                    }
                }
            });
        }
    }
}
