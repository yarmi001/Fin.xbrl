using System;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using Fin.Contracts.Dto;
using Fin.Contracts.Services;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Xbrl.Generation;

namespace Fin.Service.Wcf
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public sealed class XbrlService : IXbrlService
    {
        private readonly Func<IUnitOfWork> _uowFactory;
        private readonly ILogger _logger;

        public XbrlService(Func<IUnitOfWork> uowFactory, ILogger logger)
        {
            _uowFactory = uowFactory ?? throw new ArgumentNullException(nameof(uowFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<XbrlExportResultDto> ExportAsync(long reportId, string outputPath)
        {
            SecurityHelper.EnsureRole(SecurityHelper.BuildersGroup);

            try
            {
                using (var uow = _uowFactory())
                {
                    var generator = new XbrlGenerator(uow.Reports, uow.Taxonomies, _logger);
                    var result = await generator.GenerateInstanceAsync(reportId, outputPath, CancellationToken.None)
                        .ConfigureAwait(false);

                    if (!result.IsSuccess)
                    {
                        return new XbrlExportResultDto
                        {
                            Success = false,
                            FilePath = outputPath,
                            Error = result.Error != null ? result.Error.ToString() : "Export failed."
                        };
                    }

                    await uow.Reports.UpdateStatusAsync(reportId, ReportStatus.Exported, CancellationToken.None)
                        .ConfigureAwait(false);

                    return new XbrlExportResultDto
                    {
                        Success = true,
                        FilePath = result.Value,
                        Error = null
                    };
                }
            }
            catch (FaultException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("ExportAsync failed for report " + reportId, ex);
                return new XbrlExportResultDto
                {
                    Success = false,
                    FilePath = outputPath,
                    Error = ex.Message
                };
            }
        }
    }
}
