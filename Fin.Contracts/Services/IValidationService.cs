using System.ServiceModel;
using System.Threading.Tasks;
using Fin.Contracts.Dto;

namespace Fin.Contracts.Services
{
    [ServiceContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public interface IValidationService
    {
        [OperationContract]
        Task<JobAcceptedDto> EnqueueValidationAsync(long reportId);

        [OperationContract]
        Task<ValidationResultDto> GetValidationResultAsync(long reportId);
    }
}
