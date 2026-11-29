# Fin.Xbrl

Распределённая система сборки, валидации и выгрузки финансовой отчётности в XBRL (.NET Framework 4.7.2, C# 7.3).

## Схема узлов

```
┌─────────────┐   REST :8080    ┌──────────────┐
│ Fin.Client  │────────────────▶│ Fin.Api.Rest │──┐
│    .Ui      │  NetTcp :8081   └──────────────┘  │
└──────┬──────┘◀───────┐                          │
       │               │   ┌──────────────────┐   │
       └───────────────┼──▶│ Fin.Service.Wcf  │◀──┘
                       │   │ Build|Valid|Xbrl │
                       │   └────────┬─────────┘
                       │            │ Oracle.ManagedDataAccess
                       │            ▼
                       │   ┌──────────────────┐
                       └───│ Oracle FIN_XBRL  │  (BuildJob state)
                           │ PKG_* packages   │
                           └──────────────────┘
```

## Сборка (Windows / VS 2019+)

```bat
nuget restore Fin.Xbrl.sln
msbuild Fin.Xbrl.sln /p:Configuration=Debug /p:TargetFrameworkVersion=v4.7.2
```

Пакеты: Oracle.ManagedDataAccess, NLog, xUnit, OWIN/Web API 2, Swashbuckle. DevExpress и FastReport — опциональны (см. docs/ASSUMPTIONS.md).

## Oracle

```bat
sqlplus FIN_APP/pass@ORCL @Fin.Db\Migrations\V001__schema.sql
@Fin.Db\Migrations\V002__pkg_report_build.sql
@Fin.Db\Migrations\V003__pkg_validation.sql
@Fin.Db\Migrations\V004__pkg_xbrl_export.sql
@Fin.Db\Migrations\V005__seed.sql
```

Connection string `FinOracle` — в App.config хостов; шифрование: `aspnet_regiis -pef connectionStrings .`

## Запуск

1. `Fin.Service.Wcf` — net.tcp://localhost:8081/{Build,Validation,Xbrl}
2. `Fin.Api.Rest` — http://localhost:8080/swagger
3. `Fin.Client.Ui` — список отчётов → Собрать → Валидация → XBRL / PDF

## Тесты

```bat
nuget restore Fin.Tests\packages.config -PackagesDirectory packages
msbuild Fin.Tests\Fin.Tests.csproj
packages\xunit.runner.console.*\tools\net472\xunit.console.exe Fin.Tests\bin\Debug\Fin.Tests.dll
```

## Сквозной сценарий

создать Report → EnqueueBuild → Validate → GenerateInstance (XBRL 2.1) → ReportPrintService.ExportPdfAsync
