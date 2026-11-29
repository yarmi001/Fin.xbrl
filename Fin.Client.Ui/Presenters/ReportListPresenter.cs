using System;
using System.Collections.Generic;
using Fin.Client.Ui.Views;
using Fin.Contracts.Dto;

namespace Fin.Client.Ui.Presenters
{
    public sealed class ReportListPresenter
    {
        private readonly ReportListView _view;

        public ReportListPresenter(ReportListView view)
        {
            _view = view;
        }

        public void LoadSample()
        {
            // Offline sample until REST list is wired; replace with gateway.ListReportsAsync.
            var sample = new List<ReportDto>
            {
                new ReportDto
                {
                    Id = 1,
                    ExternalId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Code = "FR-2024-Q4",
                    Title = "Отчётность 2024 Q4",
                    Status = "Draft",
                    Forms = new List<ReportFormDto>
                    {
                        new ReportFormDto
                        {
                            FormCode = "BS",
                            Title = "Баланс",
                            Cells = new List<ReportCellDto>
                            {
                                new ReportCellDto { RowCode = "1100", ColumnCode = "3", ConceptQName = "fin:Assets", NumericValue = 1000m },
                                new ReportCellDto { RowCode = "1300", ColumnCode = "3", ConceptQName = "fin:Equity", NumericValue = 400m },
                                new ReportCellDto { RowCode = "1400", ColumnCode = "3", ConceptQName = "fin:Liabilities", NumericValue = 600m }
                            }
                        },
                        new ReportFormDto
                        {
                            FormCode = "PL",
                            Title = "ОФР",
                            Cells = new List<ReportCellDto>
                            {
                                new ReportCellDto { RowCode = "2110", ColumnCode = "3", ConceptQName = "fin:Revenue", NumericValue = 250m },
                                new ReportCellDto { RowCode = "2400", ColumnCode = "3", ConceptQName = "fin:NetIncome", NumericValue = 50m }
                            }
                        }
                    }
                }
            };
            _view.Bind(sample);
        }

        public void Bind(IList<ReportDto> reports) => _view.Bind(reports);
    }
}
