using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Fin.Contracts.Dto;

namespace Fin.Client.Ui.Views
{
    public sealed class PivotView : UserControl
    {
        private readonly DataGridView _grid;

        public PivotView()
        {
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            // Target control: DevExpress.XtraPivotGrid.PivotGridControl
            // (RowArea=FormCode, ColumnArea=ColumnCode, DataArea=NumericValue Sum)
            Controls.Add(_grid);
        }

        public void Bind(IEnumerable<ReportFormDto> forms)
        {
            var rows = forms.SelectMany(f => (f.Cells ?? new List<ReportCellDto>())
                .Select(c => new
                {
                    f.FormCode,
                    c.RowCode,
                    c.ColumnCode,
                    c.ConceptQName,
                    c.NumericValue
                })).ToList();
            _grid.DataSource = rows;
        }
    }
}
