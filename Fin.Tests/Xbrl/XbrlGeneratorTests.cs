using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Fin.Core.Common;
using Fin.Core.Enums;
using Fin.Core.Interfaces;
using Fin.Core.Models;
using Fin.Xbrl.Generation;
using Fin.Xbrl.Taxonomy;
using Fin.Xbrl.Validation;
using Xunit;

namespace Fin.Tests.Xbrl
{
    public sealed class XbrlGeneratorTests
    {
        [Fact]
        public async Task GenerateInstance_WritesFile_AndValidates()
        {
            var report = CreateReport();
            var taxonomy = CreateTaxonomy();
            var reportRepo = new StubReportRepository(report);
            var taxRepo = new StubTaxonomyRepository(taxonomy);
            var generator = new XbrlGenerator(reportRepo, taxRepo, new StubLogger());

            var path = Path.Combine(Path.GetTempPath(), "fin-xbrl-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                var result = await generator.GenerateInstanceAsync(report.Id, path, CancellationToken.None).ConfigureAwait(false);
                Assert.True(result.IsSuccess);
                Assert.True(File.Exists(path));

                var xsd = Path.GetFullPath(Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "..", "..", "..", "Fin.Xbrl", "Taxonomy", "Sample", "fin-entry.xsd"));

                if (!File.Exists(xsd))
                {
                    xsd = Path.GetFullPath(Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "Fin.Xbrl", "Taxonomy", "Sample", "fin-entry.xsd"));
                }

                if (!File.Exists(xsd))
                {
                    // Fall back to validating against in-memory taxonomy model
                    var model = new TaxonomyLoader().Load(taxonomy);
                    var validation = new InstanceValidator().Validate(path, model);
                    Assert.True(validation.IsSuccess, validation.IsSuccess ? null : validation.Error.Message);
                }
                else
                {
                    var validation = await generator.ValidateInstanceAsync(path, xsd, CancellationToken.None).ConfigureAwait(false);
                    Assert.True(validation.IsSuccess, validation.IsSuccess ? null : validation.Error.Message);
                }
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Fact]
        public void ContextFactory_DeduplicatesByEntityAndPeriod()
        {
            var factory = new XbrlContextFactory();
            var entity = new Entity { Code = "E1", Inn = "7700000000", IdentifierScheme = "http://www.nalog.ru" };
            var period = new Period
            {
                StartDate = new DateTime(2024, 1, 1),
                EndDate = new DateTime(2024, 12, 31),
                IsInstant = true
            };

            var c1 = factory.GetOrCreate(entity, period, true);
            var c2 = factory.GetOrCreate(entity, period, true);

            Assert.Equal(c1, c2);
            Assert.Equal(1, factory.Contexts.Count);
        }

        [Fact]
        public void InstanceBuilder_DeduplicatesContextsInDocument()
        {
            var report = CreateReport();
            report.Forms[0].Cells.Add(new ReportCell
            {
                RowCode = "L",
                ColumnCode = "C1",
                ConceptQName = "fin:Liabilities",
                NumericValue = 40m,
                Decimals = 0,
                UnitRef = AppConstants.DefaultCurrencyUnit
            });

            var model = new TaxonomyLoader().Load(CreateTaxonomy());
            var doc = new XbrlInstanceBuilder().Build(report, model);

            XNamespace xbrli = AppConstants.XbrlNamespace;
            var contexts = doc.Root.Elements(xbrli + "context").ToList();
            Assert.Equal(1, contexts.Count);
        }

        private static Report CreateReport()
        {
            return new Report
            {
                Id = 10,
                TaxonomyId = 1,
                Entity = new Entity
                {
                    Id = 1,
                    Code = "ORG",
                    Inn = "7701234567",
                    IdentifierScheme = "http://www.nalog.ru"
                },
                Period = new Period
                {
                    Id = 1,
                    Code = "2024",
                    StartDate = new DateTime(2024, 1, 1),
                    EndDate = new DateTime(2024, 12, 31),
                    IsInstant = true
                },
                Forms = new List<ReportForm>
                {
                    new ReportForm
                    {
                        FormCode = "BS",
                        Cells = new List<ReportCell>
                        {
                            new ReportCell
                            {
                                RowCode = "A",
                                ColumnCode = "C1",
                                ConceptQName = "fin:Assets",
                                NumericValue = 100m,
                                Decimals = 0,
                                UnitRef = AppConstants.DefaultCurrencyUnit
                            },
                            new ReportCell
                            {
                                RowCode = "E",
                                ColumnCode = "C1",
                                ConceptQName = "fin:Equity",
                                NumericValue = 60m,
                                Decimals = 0,
                                UnitRef = AppConstants.DefaultCurrencyUnit
                            }
                        }
                    }
                }
            };
        }

        private static Taxonomy CreateTaxonomy()
        {
            return new Taxonomy
            {
                Id = 1,
                Code = "FIN2024",
                NamespaceUri = "http://fin.xbrl.local/taxonomy/2024",
                NamespacePrefix = "fin",
                EntryPointUri = "fin-entry.xsd",
                Elements = new List<TaxonomyElement>
                {
                    El("Assets", "instant", "debit"),
                    El("Liabilities", "instant", "credit"),
                    El("Equity", "instant", "credit"),
                    El("Revenue", "duration", "credit"),
                    El("NetIncome", "duration", "credit")
                }
            };
        }

        private static TaxonomyElement El(string name, string period, string balance)
        {
            return new TaxonomyElement
            {
                Name = name,
                QName = "fin:" + name,
                TypeName = "xbrli:monetaryItemType",
                PeriodType = period,
                Balance = balance,
                IsAbstract = false,
                IsNillable = true,
                SubstitutionGroup = "xbrli:item"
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
            private readonly Report _report;

            public StubReportRepository(Report report)
            {
                _report = report;
            }

            public Task<Report> GetByIdAsync(long id, CancellationToken ct) => Task.FromResult(_report);
            public Task<Report> GetByExternalIdAsync(Guid externalId, CancellationToken ct) => Task.FromResult<Report>(null);
            public Task<IReadOnlyList<Report>> ListAsync(long? entityId, long? periodId, CancellationToken ct)
                => Task.FromResult((IReadOnlyList<Report>)new List<Report>());
            public Task<long> InsertAsync(Report report, CancellationToken ct) => Task.FromResult(1L);
            public Task UpdateStatusAsync(long reportId, ReportStatus status, CancellationToken ct) => Task.CompletedTask;
            public Task SaveFormCellsAsync(long formId, IReadOnlyList<ReportCell> cells, CancellationToken ct) => Task.CompletedTask;
            public Task<IReadOnlyList<ReportForm>> GetFormsWithCellsAsync(long reportId, CancellationToken ct)
                => Task.FromResult((IReadOnlyList<ReportForm>)_report.Forms);
        }

        private sealed class StubTaxonomyRepository : ITaxonomyRepository
        {
            private readonly Taxonomy _taxonomy;

            public StubTaxonomyRepository(Taxonomy taxonomy)
            {
                _taxonomy = taxonomy;
            }

            public Task<Taxonomy> GetByIdAsync(long id, CancellationToken ct) => Task.FromResult(_taxonomy);
            public Task<Taxonomy> GetByCodeAsync(string code, CancellationToken ct) => Task.FromResult(_taxonomy);
            public Task<Taxonomy> GetWithElementsAsync(long id, CancellationToken ct) => Task.FromResult(_taxonomy);
        }
    }
}
