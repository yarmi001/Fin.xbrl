# Assumptions

- Logger: NLog (ILogger abstraction in Fin.Core, NLog adapter in host projects).
- UI: WinForms MVP; DataGridView as stand-in for DevExpress GridControl/PivotGridControl (DX 21.2 refs commented in csproj until packages restored).
- FastReport: FastReport.OpenSource NuGet where licensed FastReport.NET is unavailable.
- WCF host: self-host Console/Windows Service (Fin.Service.Wcf), not IIS.
- REST: OWIN self-host (Microsoft.Owin.SelfHost) + Web API 2; IIS optional via web.config.
- Oracle: schema FIN_XBRL, user FIN_APP; connection string encrypted via Protected Configuration (RsaProtectedConfigurationProvider).
- Taxonomy sample: minimal custom taxonomy under Fin.Xbrl/Taxonomy/Sample (not full IFRS).
- Auth roles: Windows groups mapped to Builder/Validator/Approver/Viewer; REST uses basic + Windows in debug.
- MaxDegreeOfParallelism default: Environment.ProcessorCount (config key Parallelism:MaxDegree).
- Job idempotency: UNIQUE(JobId) + status machine Pending→Running→Succeeded|Failed; retry only from Failed/Pending.
- Target: Visual Studio 2019+, .NET Framework 4.7.2, C# 7.3; builds on Windows (Linux hosts source only).
