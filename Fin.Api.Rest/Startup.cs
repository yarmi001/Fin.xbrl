using System.Web.Http;
using Fin.Api.Rest.Filters;
using Owin;
using Swashbuckle.Application;

namespace Fin.Api.Rest
{
    public sealed class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            var config = new HttpConfiguration();

            config.MapHttpAttributeRoutes();
            config.Filters.Add(new ApiExceptionFilter());

            config.Formatters.Remove(config.Formatters.XmlFormatter);
            config.Formatters.JsonFormatter.SerializerSettings.NullValueHandling =
                Newtonsoft.Json.NullValueHandling.Ignore;

            config
                .EnableSwagger(c =>
                {
                    c.SingleApiVersion("v1", "Fin.Xbrl REST API");
                    c.DescribeAllEnumsAsStrings();
                })
                .EnableSwaggerUi(c =>
                {
                    c.DocumentTitle("Fin.Xbrl API");
                });

            // Force composition root initialization.
            var _ = AppServices.Instance;

            app.UseWebApi(config);
        }
    }
}
