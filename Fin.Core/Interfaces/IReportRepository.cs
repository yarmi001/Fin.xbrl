using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Enums;
using Fin.Core.Models;

namespace Fin.Core.Interfaces
{
    public interface IReportRepository
    {
        Task<Report> GetByIdAsync(long id, CancellationToken ct);
        Task<Report> GetByExternalIdAsync(Guid externalId, CancellationToken ct);
        Task<IReadOnlyList<Report>> ListAsync(long? entityId, long? periodId, CancellationToken ct);
        Task<long> InsertAsync(Report report, CancellationToken ct);
        Task UpdateStatusAsync(long reportId, ReportStatus status, CancellationToken ct);
        Task SaveFormCellsAsync(long formId, IReadOnlyList<ReportCell> cells, CancellationToken ct);
        Task<IReadOnlyList<ReportForm>> GetFormsWithCellsAsync(long reportId, CancellationToken ct);
    }
}
