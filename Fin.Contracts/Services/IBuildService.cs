using System;
using System.ServiceModel;
using System.Threading.Tasks;
using Fin.Contracts.Dto;

namespace Fin.Contracts.Services
{
    [ServiceContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public interface IBuildService
    {
        [OperationContract]
        Task<JobAcceptedDto> EnqueueBuildAsync(long reportId);

        [OperationContract]
        Task<JobStatusDto> GetJobStatusAsync(Guid jobId);
    }
}
