using System;
using System.Drawing;
using System.Windows.Forms;

namespace Fin.Client.Ui.Views
{
    public sealed class MainForm : Form
    {
        private readonly TabControl _tabs;
        public ReportListView ReportList { get; }
        public FormEditorView FormEditor { get; }
        public PivotView Pivot { get; }

        public event EventHandler BuildClicked;
        public event EventHandler ValidateClicked;
        public event EventHandler ExportXbrlClicked;
        public event EventHandler ExportPdfClicked;

        public MainForm()
        {
            Text = "Fin.Xbrl — финансовая отчётность";
            Width = 1280;
            Height = 800;
            StartPosition = FormStartPosition.CenterScreen;

            var toolbar = new ToolStrip();
            toolbar.Items.Add(new ToolStripButton("Собрать", null, (s, e) => BuildClicked?.Invoke(this, EventArgs.Empty)));
            toolbar.Items.Add(new ToolStripButton("Валидация", null, (s, e) => ValidateClicked?.Invoke(this, EventArgs.Empty)));
            toolbar.Items.Add(new ToolStripButton("XBRL", null, (s, e) => ExportXbrlClicked?.Invoke(this, EventArgs.Empty)));
            toolbar.Items.Add(new ToolStripButton("PDF", null, (s, e) => ExportPdfClicked?.Invoke(this, EventArgs.Empty)));

            _tabs = new TabControl { Dock = DockStyle.Fill };
            ReportList = new ReportListView { Dock = DockStyle.Fill };
            FormEditor = new FormEditorView { Dock = DockStyle.Fill };
            Pivot = new PivotView { Dock = DockStyle.Fill };

            _tabs.TabPages.Add(new TabPage("Отчёты") { Controls = { ReportList } });
            _tabs.TabPages.Add(new TabPage("Форма") { Controls = { FormEditor } });
            _tabs.TabPages.Add(new TabPage("Сводная") { Controls = { Pivot } });

            var status = new StatusStrip();
            status.Items.Add(new ToolStripStatusLabel("Готово") { Name = "statusLabel" });

            Controls.Add(_tabs);
            Controls.Add(toolbar);
            Controls.Add(status);
            toolbar.Dock = DockStyle.Top;
        }

        public void SetStatus(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => SetStatus(text)));
                return;
            }
            var strip = Controls[Controls.Count - 1] as StatusStrip;
            if (strip != null && strip.Items.Count > 0)
                strip.Items[0].Text = text;
        }

        public void ShowError(string message)
        {
            MessageBox.Show(this, message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public void ShowInfo(string message)
        {
            MessageBox.Show(this, message, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
