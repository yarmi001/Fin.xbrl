using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Models;

namespace Fin.Core.Interfaces
{
    public interface ITaxonomyRepository
    {
        Task<Taxonomy> GetByIdAsync(long id, CancellationToken ct);
        Task<Taxonomy> GetByCodeAsync(string code, CancellationToken ct);
        Task<Taxonomy> GetWithElementsAsync(long id, CancellationToken ct);
    }
}
