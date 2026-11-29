using System;
using System.Threading;
using System.Threading.Tasks;

namespace Fin.Core.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IReportRepository Reports { get; }
        IBuildJobRepository BuildJobs { get; }
        IValidationRuleRepository ValidationRules { get; }
        ITaxonomyRepository Taxonomies { get; }
        Task CommitAsync(CancellationToken ct);
        Task RollbackAsync(CancellationToken ct);
    }
}
