using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using Fin.Contracts.Dto;
using Fin.Core.Enums;
using Fin.Xbrl.Generation;

namespace Fin.Api.Rest.Controllers
{
    [RoutePrefix("api/v1/xbrl")]
    public sealed class XbrlController : ApiController
    {
        public sealed class ExportRequest
        {
            public string OutputPath { get; set; }
        }

        [HttpPost]
        [Route("{reportId:long}/export")]
        public async Task<IHttpActionResult> Export(long reportId, [FromBody] ExportRequest request, CancellationToken ct = default(CancellationToken))
        {
            var outputPath = request != null ? request.OutputPath : null;
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                return Content(HttpStatusCode.BadRequest, new ApiErrorDto
                {
                    Code = "INVALID_PATH",
                    Message = "OutputPath is required."
                });
            }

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

                var generator = new XbrlGenerator(uow.Reports, uow.Taxonomies, AppServices.Instance.Logger);
                var result = await generator.GenerateInstanceAsync(reportId, outputPath, ct).ConfigureAwait(false);

                if (!result.IsSuccess)
                {
                    return Content(HttpStatusCode.BadRequest, new XbrlExportResultDto
                    {
                        Success = false,
                        FilePath = outputPath,
                        Error = result.Error != null ? result.Error.ToString() : "Export failed."
                    });
                }

                await uow.Reports.UpdateStatusAsync(reportId, ReportStatus.Exported, ct).ConfigureAwait(false);

                return Ok(new XbrlExportResultDto
                {
                    Success = true,
                    FilePath = result.Value,
                    Error = null
                });
            }
        }
    }
}
