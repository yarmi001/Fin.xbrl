using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using Fin.Contracts.Dto;
using Fin.Core.Enums;
using Fin.Core.Models;
using Fin.Validation.Engine;

namespace Fin.Api.Rest.Controllers
{
    [RoutePrefix("api/v1/validation")]
    public sealed class ValidationController : ApiController
    {
        [HttpPost]
        [Route("{reportId:long}")]
        public async Task<IHttpActionResult> Enqueue(long reportId, CancellationToken ct = default(CancellationToken))
        {
            var jobId = Guid.NewGuid();
            var logger = AppServices.Instance.Logger;

            using (var uow = AppServices.Instance.UnitOfWorkFactory())
            {
                var report = await uow.Reports.GetByIdAsync(reportId, ct).ConfigureAwait(false);
                if (report == null)
                {
                    return Content(HttpStatusCode.NotFound, new ApiErrorDto
                    {
                        Code = "NOT_FOUND",
                        Message = "Report " + reportId + " was not found."
                    });
                }

                var job = new BuildJob
                {
                    JobId = jobId,
                    ReportId = reportId,
                    JobType = "Validate",
                    Status = BuildJobStatus.Pending,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = Environment.UserName
                };
                await uow.BuildJobs.InsertAsync(job, ct).ConfigureAwait(false);
                await uow.Reports.UpdateStatusAsync(reportId, ReportStatus.Validating, ct).ConfigureAwait(false);
            }

            var captureJobId = jobId;
            var captureReportId = reportId;
            _ = Task.Run(async () =>
            {
                try
                {
                    using (var uow = AppServices.Instance.UnitOfWorkFactory())
                    {
                        await uow.BuildJobs.TryMarkRunningAsync(captureJobId, Environment.MachineName, CancellationToken.None)
                            .ConfigureAwait(false);

                        var engine = new ValidationEngine(uow.Reports, uow.ValidationRules, logger);
                        var result = await engine.ValidateAsync(captureReportId, captureJobId, CancellationToken.None)
                            .ConfigureAwait(false);

                        if (result.IsSuccess)
                        {
                            AppServices.Instance.ValidationResults[captureReportId] = DtoMapper.ToDto(result.Value);
                            var status = result.Value.IsValid ? ReportStatus.Validated : ReportStatus.Invalid;
                            await uow.Reports.UpdateStatusAsync(captureReportId, status, CancellationToken.None)
                                .ConfigureAwait(false);
                            await uow.BuildJobs.MarkFinishedAsync(captureJobId, BuildJobStatus.Succeeded, null, CancellationToken.None)
                                .ConfigureAwait(false);
                        }
                        else
                        {
                            var message = result.Error != null ? result.Error.Message : "Validation failed.";
                            AppServices.Instance.ValidationResults[captureReportId] = new ValidationResultDto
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
                    logger.Error("Background validation failed for report " + captureReportId, ex);
                }
            });

            return Content(HttpStatusCode.Accepted, new JobAcceptedDto
            {
                JobId = jobId,
                ReportId = reportId
            });
        }

        [HttpGet]
        [Route("{reportId:long}")]
        public IHttpActionResult GetResult(long reportId)
        {
            ValidationResultDto dto;
            if (AppServices.Instance.ValidationResults.TryGetValue(reportId, out dto))
            {
                return Ok(dto);
            }

            return Content(HttpStatusCode.NotFound, new ApiErrorDto
            {
                Code = "PENDING",
                Message = "No validation result available for report " + reportId + "."
            });
        }
    }
}
