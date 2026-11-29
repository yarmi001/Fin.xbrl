using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Core.Models;

namespace Fin.Build
{
    public sealed class ReportBuilder : IReportBuilder
    {
        private readonly IReportRepository _reports;
        private readonly IBuildJobRepository _jobs;
        private readonly ILogger _logger;
        private readonly string _nodeId;

        public ReportBuilder(IReportRepository reports, IBuildJobRepository jobs, ILogger logger)
        {
            _reports = reports ?? throw new ArgumentNullException(nameof(reports));
            _jobs = jobs ?? throw new ArgumentNullException(nameof(jobs));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _nodeId = Environment.MachineName;
        }

        public ReportBuilder(IUnitOfWork uow, ILogger logger)
            : this(
                uow != null ? uow.Reports : null,
                uow != null ? uow.BuildJobs : null,
                logger)
        {
        }

        public async Task<Result<Guid>> EnqueueBuildAsync(long reportId, string userName, CancellationToken ct)
        {
            try
            {
                var report = await _reports.GetByIdAsync(reportId, ct).ConfigureAwait(false);
                if (report == null)
                {
                    return Result.Fail<Guid>("NOT_FOUND", "Report " + reportId + " was not found.");
                }

                var jobId = Guid.NewGuid();
                var job = new BuildJob
                {
                    JobId = jobId,
                    ReportId = reportId,
                    JobType = "Build",
                    Status = BuildJobStatus.Pending,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = string.IsNullOrWhiteSpace(userName) ? Environment.UserName : userName,
                    Attempt = 0
                };

                await _jobs.InsertAsync(job, ct).ConfigureAwait(false);
                await _reports.UpdateStatusAsync(reportId, ReportStatus.Building, ct).ConfigureAwait(false);

                _logger.Info("Enqueued build job " + jobId + " for report " + reportId);
                return Result.Ok(jobId);
            }
            catch (Exception ex)
            {
                _logger.Error("EnqueueBuildAsync failed for report " + reportId, ex);
                return Result.Fail<Guid>("BUILD_ENQUEUE", ex.Message);
            }
        }

        public async Task<Result> BuildAsync(Guid jobId, CancellationToken ct)
        {
            BuildJob job = null;
            try
            {
                job = await _jobs.GetByJobIdAsync(jobId, ct).ConfigureAwait(false);
                if (job == null)
                {
                    return Result.Fail("NOT_FOUND", "Job " + jobId + " was not found.");
                }

                if (job.Status == BuildJobStatus.Succeeded)
                {
                    _logger.Info("Job " + jobId + " already succeeded; idempotent return.");
                    return Result.Ok();
                }

                var marked = await _jobs.TryMarkRunningAsync(jobId, _nodeId, ct).ConfigureAwait(false);
                if (!marked && job.Status != BuildJobStatus.Running)
                {
                    job = await _jobs.GetByJobIdAsync(jobId, ct).ConfigureAwait(false);
                    if (job != null && job.Status == BuildJobStatus.Succeeded)
                    {
                        return Result.Ok();
                    }

                    return Result.Fail("JOB_STATE", "Unable to mark job " + jobId + " as Running.");
                }

                await _reports.UpdateStatusAsync(job.ReportId, ReportStatus.Building, ct).ConfigureAwait(false);

                var report = await _reports.GetByIdAsync(job.ReportId, ct).ConfigureAwait(false);
                if (report == null)
                {
                    await FailJobAsync(jobId, job.ReportId, "Report not found.", ct).ConfigureAwait(false);
                    return Result.Fail("NOT_FOUND", "Report " + job.ReportId + " was not found.");
                }

                var forms = await _reports.GetFormsWithCellsAsync(job.ReportId, ct).ConfigureAwait(false);
                if (forms == null || forms.Count == 0)
                {
                    forms = SynthesizePlaceholderForms(report);
                }

                var options = ParallelOptionsFactory.Create();
                var mapped = new ConcurrentDictionary<long, IReadOnlyList<ReportCell>>();

                Parallel.ForEach(forms, options, form =>
                {
                    var cells = MapFormCells(form);
                    mapped[form.Id] = cells;
                });

                foreach (var form in forms)
                {
                    IReadOnlyList<ReportCell> cells;
                    if (!mapped.TryGetValue(form.Id, out cells))
                    {
                        cells = Array.Empty<ReportCell>();
                    }

                    await _reports.SaveFormCellsAsync(form.Id, cells, ct).ConfigureAwait(false);
                }

                await _reports.UpdateStatusAsync(job.ReportId, ReportStatus.Built, ct).ConfigureAwait(false);
                await _jobs.MarkFinishedAsync(jobId, BuildJobStatus.Succeeded, null, ct).ConfigureAwait(false);

                _logger.Info("Build job " + jobId + " succeeded for report " + job.ReportId);
                return Result.Ok();
            }
            catch (Exception ex)
            {
                _logger.Error("BuildAsync failed for job " + jobId, ex);
                if (job != null)
                {
                    try
                    {
                        await FailJobAsync(jobId, job.ReportId, ex.Message, ct).ConfigureAwait(false);
                    }
                    catch (Exception markEx)
                    {
                        _logger.Error("Failed to mark job " + jobId + " as Failed", markEx);
                    }
                }

                return Result.Fail("BUILD", ex.Message);
            }
        }

        private async Task FailJobAsync(Guid jobId, long reportId, string message, CancellationToken ct)
        {
            await _jobs.MarkFinishedAsync(jobId, BuildJobStatus.Failed, message, ct).ConfigureAwait(false);
            await _reports.UpdateStatusAsync(reportId, ReportStatus.Draft, ct).ConfigureAwait(false);
        }

        private static List<ReportCell> MapFormCells(ReportForm form)
        {
            var source = form.Cells;
            if (source == null || source.Count == 0)
            {
                source = CreatePlaceholderCells(form);
            }

            var result = new List<ReportCell>(source.Count);
            foreach (var cell in source)
            {
                var mapped = new ReportCell
                {
                    Id = cell.Id,
                    FormId = form.Id,
                    RowCode = cell.RowCode,
                    ColumnCode = cell.ColumnCode,
                    ConceptQName = FormMapper.ResolveConceptQName(form.FormCode, cell.RowCode, cell.ColumnCode),
                    NumericValue = cell.NumericValue,
                    StringValue = cell.StringValue,
                    Decimals = cell.Decimals ?? AppConstants.DefaultDecimals,
                    UnitRef = string.IsNullOrWhiteSpace(cell.UnitRef) ? AppConstants.DefaultCurrencyUnit : cell.UnitRef,
                    ContextRef = cell.ContextRef,
                    IsNil = cell.IsNil
                };
                result.Add(mapped);
            }

            return result;
        }

        private static IReadOnlyList<ReportForm> SynthesizePlaceholderForms(Report report)
        {
            return new List<ReportForm>
            {
                new ReportForm
                {
                    Id = -1,
                    ReportId = report.Id,
                    FormCode = "BS",
                    Title = "Balance Sheet",
                    Ordinal = 1,
                    Cells = CreatePlaceholderCells(new ReportForm { FormCode = "BS", Id = -1 })
                },
                new ReportForm
                {
                    Id = -2,
                    ReportId = report.Id,
                    FormCode = "PL",
                    Title = "Profit and Loss",
                    Ordinal = 2,
                    Cells = CreatePlaceholderCells(new ReportForm { FormCode = "PL", Id = -2 })
                }
            };
        }

        private static List<ReportCell> CreatePlaceholderCells(ReportForm form)
        {
            if (string.Equals(form.FormCode, "PL", StringComparison.OrdinalIgnoreCase))
            {
                return new List<ReportCell>
                {
                    Cell(form.Id, "Revenue", "Amount", 0m),
                    Cell(form.Id, "NetIncome", "Amount", 0m)
                };
            }

            return new List<ReportCell>
            {
                Cell(form.Id, "Assets", "Amount", 0m),
                Cell(form.Id, "Liabilities", "Amount", 0m),
                Cell(form.Id, "Equity", "Amount", 0m)
            };
        }

        private static ReportCell Cell(long formId, string row, string col, decimal value)
        {
            return new ReportCell
            {
                FormId = formId,
                RowCode = row,
                ColumnCode = col,
                NumericValue = value,
                Decimals = AppConstants.DefaultDecimals,
                UnitRef = AppConstants.DefaultCurrencyUnit
            };
        }
    }
}
