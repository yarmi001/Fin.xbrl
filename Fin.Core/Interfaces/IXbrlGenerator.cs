using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;

namespace Fin.Core.Interfaces
{
    public interface IXbrlGenerator
    {
        Task<Result<string>> GenerateInstanceAsync(long reportId, string outputPath, CancellationToken ct);
        Task<Result> ValidateInstanceAsync(string instancePath, string taxonomyEntryPoint, CancellationToken ct);
    }
}
