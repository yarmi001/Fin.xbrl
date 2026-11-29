using System;
using System.Threading.Tasks;
using Fin.Contracts.Dto;
using Fin.Contracts.Services;

namespace Fin.Client.Ui.Services
{
    public sealed class UiServiceGateway
    {
        private readonly WcfClientFactory _factory;

        public UiServiceGateway(WcfClientFactory factory)
        {
            _factory = factory;
        }

        public async Task<JobAcceptedDto> EnqueueBuildAsync(long reportId)
        {
            var svc = _factory.CreateBuild();
            try
            {
                return await svc.EnqueueBuildAsync(reportId).ConfigureAwait(true);
            }
            finally
            {
                WcfClientFactory.SafeClose(svc);
            }
        }

        public async Task<JobStatusDto> GetJobStatusAsync(Guid jobId)
        {
            var svc = _factory.CreateBuild();
            try
            {
                return await svc.GetJobStatusAsync(jobId).ConfigureAwait(true);
            }
            finally
            {
                WcfClientFactory.SafeClose(svc);
            }
        }

        public async Task<JobAcceptedDto> EnqueueValidationAsync(long reportId)
        {
            var svc = _factory.CreateValidation();
            try
            {
                return await svc.EnqueueValidationAsync(reportId).ConfigureAwait(true);
            }
            finally
            {
                WcfClientFactory.SafeClose(svc);
            }
        }

        public async Task<ValidationResultDto> GetValidationResultAsync(long reportId)
        {
            var svc = _factory.CreateValidation();
            try
            {
                return await svc.GetValidationResultAsync(reportId).ConfigureAwait(true);
            }
            finally
            {
                WcfClientFactory.SafeClose(svc);
            }
        }

        public async Task<XbrlExportResultDto> ExportXbrlAsync(long reportId, string path)
        {
            var svc = _factory.CreateXbrl();
            try
            {
                return await svc.ExportAsync(reportId, path).ConfigureAwait(true);
            }
            finally
            {
                WcfClientFactory.SafeClose(svc);
            }
        }
    }
}
