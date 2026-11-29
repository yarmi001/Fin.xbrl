using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Fin.Build;
using Fin.Contracts.Dto;
using Fin.Contracts.Services;
using Fin.Core.Interfaces;

namespace Fin.Service.Wcf
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class BuildService : IBuildService
    {
        private readonly Func<IUnitOfWork> _uowFactory;
        private readonly ILogger _logger;

        public BuildService(Func<IUnitOfWork> uowFactory, ILogger logger)
        {
            _uowFactory = uowFactory ?? throw new ArgumentNullException(nameof(uowFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<JobAcceptedDto> EnqueueBuildAsync(long reportId)
        {
            SecurityHelper.EnsureRole(SecurityHelper.BuildersGroup);

            try
            {
                using (var uow = _uowFactory())
                {
                    var builder = new ReportBuilder(uow, _logger);
                    var result = await builder.EnqueueBuildAsync(
                        reportId,
                        SecurityHelper.CurrentUserName(),
                        CancellationToken.None).ConfigureAwait(false);

                    if (!result.IsSuccess)
                    {
                        throw new FaultException(result.Error != null ? result.Error.ToString() : "Enqueue failed.");
                    }

                    var jobId = result.Value;
                    // Fire-and-forget execution of the build.
                    var captureId = jobId;
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            using (var buildUow = _uowFactory())
                            {
                                var b = new ReportBuilder(buildUow, _logger);
                                await b.BuildAsync(captureId, CancellationToken.None).ConfigureAwait(false);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.Error("Background build failed for job " + captureId, ex);
                        }
                    });

                    return new JobAcceptedDto { JobId = jobId, ReportId = reportId };
                }
            }
            catch (FaultException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("EnqueueBuildAsync failed", ex);
                throw new FaultException(ex.Message);
            }
        }

        public async Task<JobStatusDto> GetJobStatusAsync(Guid jobId)
        {
            SecurityHelper.EnsureRole(SecurityHelper.ViewersGroup);

            try
            {
                using (var uow = _uowFactory())
                {
                    var job = await uow.BuildJobs.GetByJobIdAsync(jobId, CancellationToken.None).ConfigureAwait(false);
                    if (job == null)
                    {
                        throw new FaultException("Job not found: " + jobId);
                    }

                    return new JobStatusDto
                    {
                        JobId = job.JobId,
                        Status = job.Status.ToString(),
                        ErrorMessage = job.ErrorMessage,
                        FinishedAt = job.FinishedAt
                    };
                }
            }
            catch (FaultException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("GetJobStatusAsync failed", ex);
                throw new FaultException(ex.Message);
            }
        }
    }
}
