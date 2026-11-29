using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Core.Models;
using Fin.Validation.Engine;
using Fin.Validation.Rules;
using Xunit;

namespace Fin.Tests.Validation
{
    public sealed class ValidationEngineTests
    {
        [Fact]
        public void ArithmeticBalance_Pass()
        {
            var rule = new ValidationRule
            {
                Id = 1,
                Code = "A1",
                RuleType = "ARITH_BALANCE",
                Expression = "BS:TOTAL:C1=BS:A:C1+BS:B:C1",
                Severity = ValidationSeverity.Error
            };

            var forms = new List<ReportForm>
            {
                new ReportForm
                {
                    FormCode = "BS",
                    Cells = new List<ReportCell>
                    {
                        Cell("A", "C1", 10m),
                        Cell("B", "C1", 20m),
                        Cell("TOTAL", "C1", 30m)
                    }
                }
            };

            var finding = new ArithmeticBalanceRule().Evaluate(rule, forms);
            Assert.Null(finding);
        }

        [Fact]
        public void ArithmeticBalance_Fail()
        {
            var rule = new ValidationRule
            {
                Id = 1,
                Code = "A1",
                RuleType = "ARITH_BALANCE",
                Expression = "BS:TOTAL:C1=BS:A:C1+BS:B:C1",
                Severity = ValidationSeverity.Error
            };

            var forms = new List<ReportForm>
            {
                new ReportForm
                {
                    FormCode = "BS",
                    Cells = new List<ReportCell>
                    {
                        Cell("A", "C1", 10m),
                        Cell("B", "C1", 20m),
                        Cell("TOTAL", "C1", 25m)
                    }
                }
            };

            var finding = new ArithmeticBalanceRule().Evaluate(rule, forms);
            Assert.NotNull(finding);
            Assert.Equal(ValidationSeverity.Error, finding.Severity);
        }

        [Fact]
        public void RequiredCell_Missing_ProducesFinding()
        {
            var rule = new ValidationRule
            {
                Id = 2,
                Code = "R1",
                RuleType = "REQUIRED_CELL",
                Expression = "BS:A:C1",
                Severity = ValidationSeverity.Error
            };

            var forms = new List<ReportForm>
            {
                new ReportForm { FormCode = "BS", Cells = new List<ReportCell>() }
            };

            var finding = new RequiredCellRule().Evaluate(rule, forms);
            Assert.NotNull(finding);
            Assert.Equal("BS:A:C1", finding.CellRef);
        }

        [Fact]
        public void DependencyGraph_OrdersByDependsOn()
        {
            var rules = new[]
            {
                new ValidationRule { Code = "C", DependsOn = "B", Priority = 1, RuleType = "REQUIRED_CELL" },
                new ValidationRule { Code = "A", DependsOn = null, Priority = 1, RuleType = "REQUIRED_CELL" },
                new ValidationRule { Code = "B", DependsOn = "A", Priority = 1, RuleType = "REQUIRED_CELL" }
            };

            var levels = new DependencyGraph(rules).GetLevels();
            Assert.Equal(3, levels.Count);
            Assert.Equal("A", levels[0].Single().Code);
            Assert.Equal("B", levels[1].Single().Code);
            Assert.Equal("C", levels[2].Single().Code);
        }

        [Fact]
        public void DependencyGraph_DetectsCycle()
        {
            var rules = new[]
            {
                new ValidationRule { Code = "A", DependsOn = "B", RuleType = "REQUIRED_CELL" },
                new ValidationRule { Code = "B", DependsOn = "A", RuleType = "REQUIRED_CELL" }
            };

            Assert.Throws<Fin.Core.Common.ValidationException>(() => new DependencyGraph(rules).GetLevels());
        }

        [Fact]
        public async Task ValidationEngine_AggregatesFindings()
        {
            var forms = new List<ReportForm>
            {
                new ReportForm
                {
                    FormCode = "BS",
                    Cells = new List<ReportCell>
                    {
                        Cell("A", "C1", 10m),
                        Cell("B", "C1", 20m),
                        Cell("TOTAL", "C1", 99m)
                    }
                }
            };

            var rules = new List<ValidationRule>
            {
                new ValidationRule
                {
                    Id = 1,
                    Code = "REQ",
                    RuleType = "REQUIRED_CELL",
                    Expression = "BS:A:C1",
                    Severity = ValidationSeverity.Error,
                    Priority = 1
                },
                new ValidationRule
                {
                    Id = 2,
                    Code = "ARITH",
                    RuleType = "ARITH_BALANCE",
                    Expression = "BS:TOTAL:C1=BS:A:C1+BS:B:C1",
                    Severity = ValidationSeverity.Error,
                    DependsOn = "REQ",
                    Priority = 2
                }
            };

            var reportRepo = new StubReportRepository(forms);
            var ruleRepo = new StubRuleRepository(rules);
            var engine = new ValidationEngine(reportRepo, ruleRepo, new StubLogger(), maxDegreeOfParallelism: 2);

            var result = await engine.ValidateAsync(1, Guid.NewGuid(), CancellationToken.None).ConfigureAwait(false);

            Assert.True(result.IsSuccess);
            Assert.False(result.Value.IsValid);
            Assert.Contains(result.Value.Findings, f => f.RuleCode == "ARITH");
            Assert.True(ruleRepo.Saved);
        }

        private static ReportCell Cell(string row, string col, decimal value)
        {
            return new ReportCell
            {
                RowCode = row,
                ColumnCode = col,
                NumericValue = value
            };
        }

        private sealed class StubLogger : ILogger
        {
            public void Debug(string message) { }
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message, Exception ex = null) { }
        }

        private sealed class StubReportRepository : IReportRepository
        {
            private readonly IReadOnlyList<ReportForm> _forms;

            public StubReportRepository(IReadOnlyList<ReportForm> forms)
            {
                _forms = forms;
            }

            public Task<Report> GetByIdAsync(long id, CancellationToken ct)
            {
                return Task.FromResult(new Report { Id = id, TaxonomyId = 1 });
            }

            public Task<Report> GetByExternalIdAsync(Guid externalId, CancellationToken ct) => Task.FromResult<Report>(null);
            public Task<IReadOnlyList<Report>> ListAsync(long? entityId, long? periodId, CancellationToken ct)
                => Task.FromResult((IReadOnlyList<Report>)new List<Report>());
            public Task<long> InsertAsync(Report report, CancellationToken ct) => Task.FromResult(1L);
            public Task UpdateStatusAsync(long reportId, ReportStatus status, CancellationToken ct) => Task.CompletedTask;
            public Task SaveFormCellsAsync(long formId, IReadOnlyList<ReportCell> cells, CancellationToken ct) => Task.CompletedTask;
            public Task<IReadOnlyList<ReportForm>> GetFormsWithCellsAsync(long reportId, CancellationToken ct)
                => Task.FromResult(_forms);
        }

        private sealed class StubRuleRepository : IValidationRuleRepository
        {
            private readonly IReadOnlyList<ValidationRule> _rules;
            public bool Saved { get; private set; }

            public StubRuleRepository(IReadOnlyList<ValidationRule> rules)
            {
                _rules = rules;
            }

            public Task<IReadOnlyList<ValidationRule>> GetActiveRulesAsync(long? taxonomyId, CancellationToken ct)
                => Task.FromResult(_rules);

            public Task SaveResultAsync(ValidationResult result, CancellationToken ct)
            {
                Saved = true;
                return Task.CompletedTask;
            }
        }
    }
}
