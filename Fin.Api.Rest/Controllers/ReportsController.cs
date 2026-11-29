using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using Fin.Contracts.Dto;
using Fin.Core.Enums;
using Fin.Core.Models;

namespace Fin.Api.Rest.Controllers
{
    [RoutePrefix("api/v1/reports")]
    public sealed class ReportsController : ApiController
    {
        [HttpGet]
        [Route("")]
        public async Task<IHttpActionResult> List(long? entityId = null, long? periodId = null, CancellationToken ct = default(CancellationToken))
        {
            using (var uow = AppServices.Instance.UnitOfWorkFactory())
            {
                var reports = await uow.Reports.ListAsync(entityId, periodId, ct).ConfigureAwait(false);
                var dtos = (reports ?? Array.Empty<Report>()).Select(DtoMapper.ToDto).ToList();
                return Ok(dtos);
            }
        }

        [HttpGet]
        [Route("{id:long}")]
        public async Task<IHttpActionResult> GetById(long id, CancellationToken ct = default(CancellationToken))
        {
            using (var uow = AppServices.Instance.UnitOfWorkFactory())
            {
                var report = await uow.Reports.GetByIdAsync(id, ct).ConfigureAwait(false);
                if (report == null)
                {
                    return Content(HttpStatusCode.NotFound, new ApiErrorDto
                    {
                        Code = "NOT_FOUND",
                        Message = "Report " + id + " was not found."
                    });
                }

                var forms = await uow.Reports.GetFormsWithCellsAsync(id, ct).ConfigureAwait(false);
                if (forms != null)
                {
                    report.Forms = new List<ReportForm>(forms);
                }

                return Ok(DtoMapper.ToDto(report));
            }
        }

        [HttpPost]
        [Route("")]
        public async Task<IHttpActionResult> Create([FromBody] ReportDto dto, CancellationToken ct = default(CancellationToken))
        {
            if (dto == null)
            {
                return Content(HttpStatusCode.BadRequest, new ApiErrorDto
                {
                    Code = "INVALID_BODY",
                    Message = "Request body is required."
                });
            }

            var model = DtoMapper.ToModel(dto);
            model.Status = ReportStatus.Draft;
            if (string.IsNullOrWhiteSpace(model.CreatedBy))
            {
                model.CreatedBy = Environment.UserName;
            }

            using (var uow = AppServices.Instance.UnitOfWorkFactory())
            {
                var id = await uow.Reports.InsertAsync(model, ct).ConfigureAwait(false);
                model.Id = id;
                var created = await uow.Reports.GetByIdAsync(id, ct).ConfigureAwait(false);
                return Content(HttpStatusCode.Created, DtoMapper.ToDto(created ?? model));
            }
        }
    }
}
