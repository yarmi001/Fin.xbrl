using System.ServiceModel;
using System.Threading.Tasks;
using Fin.Contracts.Dto;

namespace Fin.Contracts.Services
{
    [ServiceContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public interface IXbrlService
    {
        [OperationContract]
        Task<XbrlExportResultDto> ExportAsync(long reportId, string outputPath);
    }
}
