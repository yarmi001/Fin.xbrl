using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Common;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Core.Models;

namespace Fin.Validation.Engine
{
    public sealed class ValidationEngine : IValidationEngine
    {
        private readonly IReportRepository _reportRepository;
        private readonly IValidationRuleRepository _ruleRepository;
        private readonly ILogger _logger;
        private readonly RuleEvaluator _evaluator;
        private readonly int _maxDegreeOfParallelism;

        public ValidationEngine(
            IReportRepository reportRepository,
            IValidationRuleRepository ruleRepository,
            ILogger logger,
            RuleEvaluator evaluator = null,
            int? maxDegreeOfParallelism = null)
        {
            _reportRepository = reportRepository ?? throw new ArgumentNullException(nameof(reportRepository));
            _ruleRepository = ruleRepository ?? throw new ArgumentNullException(nameof(ruleRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _evaluator = evaluator ?? new RuleEvaluator();
            _maxDegreeOfParallelism = maxDegreeOfParallelism ?? ResolveMaxDegree();
        }

        public async Task<Result<ValidationResult>> ValidateAsync(long reportId, Guid jobId, CancellationToken ct)
        {
            try
            {
                var report = await _reportRepository.GetByIdAsync(reportId, ct).ConfigureAwait(false);
                if (report == null)
                    return Result.Fail<ValidationResult>("REPORT_NOT_FOUND", "Report not found: " + reportId);

                var forms = await _reportRepository.GetFormsWithCellsAsync(reportId, ct).ConfigureAwait(false);
                var rules = await _ruleRepository.GetActiveRulesAsync(report.TaxonomyId, ct).ConfigureAwait(false);

                var findings = new ConcurrentBag<ValidationFinding>();
                var graph = new DependencyGraph(rules ?? Array.Empty<ValidationRule>());
                var levels = graph.GetLevels();

                foreach (var level in levels)
                {
                    ct.ThrowIfCancellationRequested();

                    var options = new ParallelOptions
                    {
                        MaxDegreeOfParallelism = _maxDegreeOfParallelism,
                        CancellationToken = ct
                    };

                    Parallel.ForEach(level, options, rule =>
                    {
                        var finding = _evaluator.Evaluate(rule, forms);
                        if (finding != null)
                            findings.Add(finding);
                    });
                }

                var findingList = findings.ToList();
                var result = new ValidationResult
                {
                    ReportId = reportId,
                    JobId = jobId,
                    ExecutedAt = DateTime.UtcNow,
                    Findings = findingList,
                    IsValid = findingList.All(f => f.Severity != ValidationSeverity.Error && f.Severity != ValidationSeverity.Fatal)
                };

                await _ruleRepository.SaveResultAsync(result, ct).ConfigureAwait(false);
                _logger.Info("Validation completed for report " + reportId + ", findings=" + findingList.Count);
                return Result.Ok(result);
            }
            catch (ValidationException vex)
            {
                _logger.Error("Validation failed: " + vex.Message, vex);
                return Result.Fail<ValidationResult>(vex.Code, vex.Message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Error("Unexpected validation error for report " + reportId, ex);
                return Result.Fail<ValidationResult>("VALIDATION_FAILED", ex.Message);
            }
        }

        private static int ResolveMaxDegree()
        {
            try
            {
                var raw = ConfigurationManager.AppSettings[AppConstants.ConfigMaxDegreeOfParallelism];
                int value;
                if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw, out value) && value > 0)
                    return value;
            }
            catch
            {
            }

            return Environment.ProcessorCount;
        }
    }
}
