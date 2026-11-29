using System;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;
using Fin.Core.Models;

namespace Fin.Core.Interfaces
{
    public interface IValidationEngine
    {
        Task<Result<ValidationResult>> ValidateAsync(long reportId, Guid jobId, CancellationToken ct);
    }
}
