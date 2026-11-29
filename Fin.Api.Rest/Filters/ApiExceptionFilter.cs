using System.Net;
using System.Net.Http;
using System.Web.Http.Filters;
using Fin.Contracts.Dto;
using Fin.Core.Common;

namespace Fin.Api.Rest.Filters
{
    public sealed class ApiExceptionFilter : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            var domain = context.Exception as DomainException;
            var dto = new ApiErrorDto
            {
                Code = domain != null ? domain.Code : "UNHANDLED",
                Message = context.Exception.Message
            };

            var status = domain != null ? HttpStatusCode.BadRequest : HttpStatusCode.InternalServerError;
            context.Response = context.Request.CreateResponse(status, dto);
        }
    }
}
