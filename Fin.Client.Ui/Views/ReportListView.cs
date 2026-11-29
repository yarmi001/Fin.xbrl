using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Fin.Contracts.Dto;

namespace Fin.Client.Ui.Views
{
    public sealed class ReportListView : UserControl
    {
        private readonly DataGridView _grid;
        public event EventHandler SelectionChanged;

        public ReportListView()
        {
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = true,
                MultiSelect = false
            };
            _grid.SelectionChanged += (s, e) => SelectionChanged?.Invoke(this, EventArgs.Empty);

            // DevExpress GridControl drop-in: replace DataGridView with GridControl + GridView
            // when DevExpress.Win packages are restored (see ASSUMPTIONS.md).
            Controls.Add(_grid);
        }

        public void Bind(IList<ReportDto> reports)
        {
            _grid.DataSource = null;
            _grid.DataSource = reports;
        }

        public ReportDto SelectedReport
        {
            get
            {
                if (_grid.CurrentRow == null) return null;
                return _grid.CurrentRow.DataBoundItem as ReportDto;
            }
        }
    }
}
