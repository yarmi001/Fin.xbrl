using System;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Enums;
using Fin.Core.Models;

namespace Fin.Core.Interfaces
{
    public interface IBuildJobRepository
    {
        Task<BuildJob> GetByJobIdAsync(Guid jobId, CancellationToken ct);
        Task<long> InsertAsync(BuildJob job, CancellationToken ct);
        Task<bool> TryMarkRunningAsync(Guid jobId, string nodeId, CancellationToken ct);
        Task MarkFinishedAsync(Guid jobId, BuildJobStatus status, string errorMessage, CancellationToken ct);
    }
}
