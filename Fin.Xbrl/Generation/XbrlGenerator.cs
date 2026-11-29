using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;
using Fin.Core.Interfaces;
using Fin.Xbrl.Taxonomy;
using Fin.Xbrl.Validation;

namespace Fin.Xbrl.Generation
{
    public sealed class XbrlGenerator : IXbrlGenerator
    {
        private readonly IReportRepository _reportRepository;
        private readonly ITaxonomyRepository _taxonomyRepository;
        private readonly ILogger _logger;
        private readonly TaxonomyLoader _taxonomyLoader;
        private readonly XbrlInstanceBuilder _instanceBuilder;
        private readonly InstanceValidator _instanceValidator;

        public XbrlGenerator(
            IReportRepository reportRepository,
            ITaxonomyRepository taxonomyRepository,
            ILogger logger)
        {
            _reportRepository = reportRepository ?? throw new ArgumentNullException(nameof(reportRepository));
            _taxonomyRepository = taxonomyRepository ?? throw new ArgumentNullException(nameof(taxonomyRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _taxonomyLoader = new TaxonomyLoader();
            _instanceBuilder = new XbrlInstanceBuilder();
            _instanceValidator = new InstanceValidator();
        }

        public async Task<Result<string>> GenerateInstanceAsync(long reportId, string outputPath, CancellationToken ct)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(outputPath))
                    return Result.Fail<string>("XBRL_PATH", "Output path is required.");

                var report = await _reportRepository.GetByIdAsync(reportId, ct).ConfigureAwait(false);
                if (report == null)
                    return Result.Fail<string>("REPORT_NOT_FOUND", "Report not found: " + reportId);

                var forms = await _reportRepository.GetFormsWithCellsAsync(reportId, ct).ConfigureAwait(false);
                report.Forms = forms != null ? new System.Collections.Generic.List<Fin.Core.Models.ReportForm>(forms) : report.Forms;

                var taxonomy = await _taxonomyRepository.GetWithElementsAsync(report.TaxonomyId, ct).ConfigureAwait(false);
                if (taxonomy == null)
                    return Result.Fail<string>("TAXONOMY_NOT_FOUND", "Taxonomy not found: " + report.TaxonomyId);

                var model = _taxonomyLoader.Load(taxonomy);
                var document = _instanceBuilder.Build(report, model);

                var directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                document.Save(outputPath);
                _logger.Info("XBRL instance written to " + outputPath);
                return Result.Ok(outputPath);
            }
            catch (XbrlException ex)
            {
                _logger.Error("XBRL generation failed: " + ex.Message, ex);
                return Result.Fail<string>(ex.Code, ex.Message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("Unexpected XBRL generation error for report " + reportId, ex);
                return Result.Fail<string>("XBRL_GENERATE", ex.Message);
            }
        }

        public Task<Result> ValidateInstanceAsync(string instancePath, string taxonomyEntryPoint, CancellationToken ct)
        {
            try
            {
                ct.ThrowIfCancellationRequested();
                TaxonomyModel model;
                if (!string.IsNullOrWhiteSpace(taxonomyEntryPoint) && File.Exists(taxonomyEntryPoint))
                    model = _taxonomyLoader.LoadFromXsd(taxonomyEntryPoint);
                else
                    return Task.FromResult(Result.Fail("TAXONOMY_ENTRY", "Taxonomy entry point not found."));

                var result = _instanceValidator.Validate(instancePath, model);
                return Task.FromResult(result);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("XBRL instance validation failed", ex);
                return Task.FromResult(Result.Fail("XBRL_VALIDATE", ex.Message));
            }
        }
    }
}
