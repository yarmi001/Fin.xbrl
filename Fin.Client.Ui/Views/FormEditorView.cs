using System.Collections.Generic;
using System.Windows.Forms;
using Fin.Contracts.Dto;

namespace Fin.Client.Ui.Views
{
    public sealed class FormEditorView : UserControl
    {
        private readonly DataGridView _grid;
        private readonly Label _title;

        public FormEditorView()
        {
            _title = new Label { Dock = DockStyle.Top, Height = 28, Text = "Форма отчёта" };
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AutoGenerateColumns = true
            };
            // Target control: DevExpress.XtraGrid.GridControl with editable GridView
            Controls.Add(_grid);
            Controls.Add(_title);
        }

        public void Bind(ReportFormDto form)
        {
            if (form == null)
            {
                _title.Text = "Форма не выбрана";
                _grid.DataSource = null;
                return;
            }
            _title.Text = form.FormCode + " — " + form.Title;
            _grid.DataSource = form.Cells ?? new List<ReportCellDto>();
        }

        public IList<ReportCellDto> GetEditedCells()
        {
            return _grid.DataSource as IList<ReportCellDto>;
        }
    }
}
