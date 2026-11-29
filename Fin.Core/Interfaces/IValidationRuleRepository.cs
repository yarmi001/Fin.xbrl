using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Models;

namespace Fin.Core.Interfaces
{
    public interface IValidationRuleRepository
    {
        Task<IReadOnlyList<ValidationRule>> GetActiveRulesAsync(long? taxonomyId, CancellationToken ct);
        Task SaveResultAsync(ValidationResult result, CancellationToken ct);
    }
}
