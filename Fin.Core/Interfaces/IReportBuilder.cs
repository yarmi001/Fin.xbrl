using System;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;

namespace Fin.Core.Interfaces
{
    public interface IReportBuilder
    {
        Task<Result<Guid>> EnqueueBuildAsync(long reportId, string userName, CancellationToken ct);
        Task<Result> BuildAsync(Guid jobId, CancellationToken ct);
    }
}
