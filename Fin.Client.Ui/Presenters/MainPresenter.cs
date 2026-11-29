using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Fin.Client.Ui.Services;
using Fin.Client.Ui.Views;
using Fin.Contracts.Dto;

namespace Fin.Client.Ui.Presenters
{
    public sealed class MainPresenter
    {
        private readonly MainForm _view;
        private readonly UiServiceGateway _gateway;
        private readonly ReportListPresenter _listPresenter;

        public MainPresenter(MainForm view, UiServiceGateway gateway)
        {
            _view = view;
            _gateway = gateway;
            _listPresenter = new ReportListPresenter(view.ReportList);
        }

        public void Init()
        {
            _view.BuildClicked += async (s, e) => await OnBuildAsync().ConfigureAwait(true);
            _view.ValidateClicked += async (s, e) => await OnValidateAsync().ConfigureAwait(true);
            _view.ExportXbrlClicked += async (s, e) => await OnExportXbrlAsync().ConfigureAwait(true);
            _view.ExportPdfClicked += (s, e) => _view.ShowInfo("PDF: используйте Fin.Reporting.ReportPrintService на сервере.");
            _view.ReportList.SelectionChanged += (s, e) => OnSelectionChanged();
            _listPresenter.LoadSample();
        }

        private ReportDto Current => _view.ReportList.SelectedReport;

        private void OnSelectionChanged()
        {
            var r = Current;
            if (r == null) return;
            if (r.Forms != null && r.Forms.Count > 0)
            {
                _view.FormEditor.Bind(r.Forms[0]);
                _view.Pivot.Bind(r.Forms);
            }
        }

        private async Task OnBuildAsync()
        {
            var r = Current;
            if (r == null) { _view.ShowError("Выберите отчёт."); return; }
            try
            {
                _view.SetStatus("Сборка...");
                var accepted = await _gateway.EnqueueBuildAsync(r.Id).ConfigureAwait(true);
                _view.SetStatus("Job " + accepted.JobId);
                _view.ShowInfo("Сборка поставлена в очередь: " + accepted.JobId);
            }
            catch (Exception ex)
            {
                _view.ShowError(ex.Message);
                _view.SetStatus("Ошибка");
            }
        }

        private async Task OnValidateAsync()
        {
            var r = Current;
            if (r == null) { _view.ShowError("Выберите отчёт."); return; }
            try
            {
                _view.SetStatus("Валидация...");
                await _gateway.EnqueueValidationAsync(r.Id).ConfigureAwait(true);
                var result = await _gateway.GetValidationResultAsync(r.Id).ConfigureAwait(true);
                _view.SetStatus(result.IsValid ? "Валидация OK" : "Есть ошибки");
                _view.ShowInfo(result.IsValid ? "Контроли пройдены." : "Найдено замечаний: " + (result.Findings?.Length ?? 0));
            }
            catch (Exception ex)
            {
                _view.ShowError(ex.Message);
                _view.SetStatus("Ошибка");
            }
        }

        private async Task OnExportXbrlAsync()
        {
            var r = Current;
            if (r == null) { _view.ShowError("Выберите отчёт."); return; }
            using (var dlg = new SaveFileDialog { Filter = "XBRL (*.xml)|*.xml", FileName = r.Code + ".xbrl.xml" })
            {
                if (dlg.ShowDialog(_view) != DialogResult.OK) return;
                try
                {
                    _view.SetStatus("Экспорт XBRL...");
                    var result = await _gateway.ExportXbrlAsync(r.Id, dlg.FileName).ConfigureAwait(true);
                    if (result.Success)
                        _view.ShowInfo("XBRL сохранён: " + result.FilePath);
                    else
                        _view.ShowError(result.Error ?? "Ошибка экспорта");
                    _view.SetStatus("Готово");
                }
                catch (Exception ex)
                {
                    _view.ShowError(ex.Message);
                }
            }
        }
    }
}
