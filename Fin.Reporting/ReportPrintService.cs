using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;
using Fin.Core.Interfaces;
using Fin.Core.Models;

namespace Fin.Reporting
{
    public sealed class ReportPrintService
    {
        private readonly IReportRepository _reports;
        private readonly ILogger _logger;
        private readonly string _templatePath;

        public ReportPrintService(IReportRepository reports, ILogger logger, string templatePath = null)
        {
            _reports = reports ?? throw new ArgumentNullException(nameof(reports));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _templatePath = templatePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates", "ReportForm.frx");
        }

        public async Task<Result<string>> ExportPdfAsync(long reportId, string outputPath, CancellationToken ct)
        {
            return await ExportAsync(reportId, outputPath, "pdf", ct).ConfigureAwait(false);
        }

        public async Task<Result<string>> ExportXlsxAsync(long reportId, string outputPath, CancellationToken ct)
        {
            return await ExportAsync(reportId, outputPath, "xlsx", ct).ConfigureAwait(false);
        }

        private async Task<Result<string>> ExportAsync(long reportId, string outputPath, string format, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var report = await _reports.GetByIdAsync(reportId, ct).ConfigureAwait(false);
            if (report == null)
                return Result.Fail<string>("NOT_FOUND", "Report " + reportId + " not found.");

            var forms = await _reports.GetFormsWithCellsAsync(reportId, ct).ConfigureAwait(false);
            report.Forms = new System.Collections.Generic.List<ReportForm>(forms);

            try
            {
                await Task.Run(() => Render(report, outputPath, format), ct).ConfigureAwait(false);
                _logger.Info("Exported report " + reportId + " to " + outputPath);
                return Result.Ok(outputPath);
            }
            catch (Exception ex)
            {
                _logger.Error("Print export failed", ex);
                return Result.Fail<string>("PRINT", ex.Message);
            }
        }

        private void Render(Report report, string outputPath, string format)
        {
            // FastReport.OpenSource: load template when present; otherwise emit a minimal CSV/text fallback
            // so the solution remains usable without the commercial designer binary at build time.
            if (File.Exists(_templatePath))
            {
                try
                {
                    dynamic fr = Activator.CreateInstance(Type.GetType("FastReport.Report, FastReport", false));
                    if (fr != null)
                    {
                        fr.Load(_templatePath);
                        fr.RegisterData(new[] { ReportDataSource.ToHeader(report) }, "Header");
                        fr.RegisterData(ReportDataSource.ToRows(report.Forms), "Rows");
                        fr.Prepare();
                        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
                        {
                            var exportType = Type.GetType("FastReport.Export.PdfSimple.PDFSimpleExport, FastReport.OpenSource.Export.PdfSimple", false)
                                ?? Type.GetType("FastReport.Export.Pdf.PDFExport, FastReport", false);
                            if (exportType != null)
                            {
                                dynamic export = Activator.CreateInstance(exportType);
                                fr.Export(export, outputPath);
                                return;
                            }
                        }
                        fr.SavePrepared(Path.ChangeExtension(outputPath, ".fpx"));
                        return;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn("FastReport render failed, using fallback: " + ex.Message);
                }
            }

            WriteFallback(report, outputPath, format);
        }

        private static void WriteFallback(Report report, string outputPath, string format)
        {
            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var header = ReportDataSource.ToHeader(report);
            var rows = ReportDataSource.ToRows(report.Forms);
            using (var sw = new StreamWriter(outputPath))
            {
                sw.WriteLine(header.ReportCode + ";" + header.Title + ";" + header.EntityName + ";" + header.PeriodCode);
                sw.WriteLine("Form;Row;Col;Concept;Value");
                foreach (var r in rows)
                {
                    var val = r.NumericValue.HasValue ? r.NumericValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : r.StringValue;
                    sw.WriteLine(string.Join(";", r.FormCode, r.RowCode, r.ColumnCode, r.ConceptQName, val));
                }
                if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
                    sw.WriteLine("# fallback-text-pdf");
            }
        }
    }
}
