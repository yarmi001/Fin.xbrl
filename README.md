# Fin.Xbrl

Система сборки, валидации и выгрузки финансовой отчётности в формат XBRL.

- Платформа: .NET Framework 4.7.2, C# 7.3
- База данных: Oracle (схема `FIN_XBRL`, пользователь приложения `FIN_APP`)
- Интерфейсы: WinForms-клиент, REST API (Swagger), WCF по `net.tcp`
- Сборка и запуск: только Windows (Visual Studio 2019+ или JetBrains Rider)

## Архитектура

```
┌──────────────────┐   HTTP :8080    ┌──────────────────┐
│  Fin.Client.Ui   │────────────────▶│  Fin.Api.Rest    │──┐
│   (WinForms)     │                 │  (OWIN + Web API)│  │
└────────┬─────────┘                 └──────────────────┘  │
         │ net.tcp :8081                                   │
         ▼                                                 ▼
┌──────────────────┐                             ┌──────────────────┐
│ Fin.Service.Wcf  │◀────────────────────────────│ WCF-клиенты      │
│ Build|Valid|Xbrl │                             └──────────────────┘
└────────┬─────────┘
         │ Oracle.ManagedDataAccess
         ▼
┌──────────────────────────────────────────────┐
│ Oracle, схема FIN_XBRL                        │
│ таблицы, пакеты PKG_*, состояние задач сборки │
└──────────────────────────────────────────────┘
```

Два хоста работают с одной и той же бизнес-логикой. REST предназначен для внешних систем и Swagger, WCF — для клиента WinForms.

## Структура репозитория

| Проект | Назначение |
|---|---|
| `Fin.Core` | Доменные модели, перечисления, интерфейсы, `Result` |
| `Fin.Contracts` | Интерфейсы WCF-сервисов и DTO (общие для хостов и клиента) |
| `Fin.Data` | Доступ к Oracle: репозитории, `OracleUnitOfWork`, NLog-логгер |
| `Fin.Db` | SQL-миграции `V001`–`V005` |
| `Fin.Build` | Сборка отчёта, параллельная обработка, маппинг форм |
| `Fin.Validation` | Движок правил валидации (арифметический баланс, перекрёстные проверки, обязательные ячейки) |
| `Fin.Xbrl` | Генерация XBRL-экземпляра, загрузка таксономии, проверка экземпляра |
| `Fin.Reporting` | Печать и экспорт в PDF через FastReport, с запасным вариантом CSV |
| `Fin.Service.Wcf` | Хост WCF (self-host, консольное приложение) |
| `Fin.Api.Rest` | Хост REST API (OWIN self-host, Web API 2, Swagger) |
| `Fin.Client.Ui` | WinForms-клиент (MVP) |
| `Fin.Tests` | Модульные тесты (xUnit) |
| `docs/ASSUMPTIONS.md` | Принятые допущения проекта |

## Требования

- Windows 10/11
- Visual Studio 2019 или 2022 либо JetBrains Rider с компонентами:
  - «Разработка классических приложений .NET»
  - .NET Framework 4.7.2 targeting pack
- Oracle Database 21c XE (рекомендуется через Docker Desktop с WSL2) или другой Oracle с сервисом `XEPDB1`
- Доступ к nuget.org для восстановления пакетов

## 1. Настройка Oracle

### 1.1. Запуск базы в Docker

```powershell
docker run -d --name oracle-xe -p 1522:1521 -e ORACLE_PASSWORD=Oracle123 gvenzl/oracle-xe:21-slim
docker logs -f oracle-xe
```

Дождитесь строки `DATABASE IS READY TO USE`. Порт хоста `1522` проброшен на `1521` контейнера. Если Oracle установлен локально на `1521`, используйте этот порт во всех командах и в `App.config`.

### 1.2. Создание пользователей

Вход под администратором в контейнер:

```powershell
docker exec -it oracle-xe sqlplus / as sysdba
```

```sql
ALTER SESSION SET CONTAINER = XEPDB1;

CREATE USER FIN_XBRL IDENTIFIED BY "FinXbrl123" QUOTA UNLIMITED ON USERS;
GRANT CREATE SESSION, CREATE TABLE, CREATE SEQUENCE, CREATE VIEW,
      CREATE PROCEDURE, CREATE TYPE, CREATE TRIGGER TO FIN_XBRL;

CREATE USER FIN_APP IDENTIFIED BY "FinApp123";
GRANT CREATE SESSION TO FIN_APP;

EXIT;
```

Если `QUOTA ... ON USERS` выдаёт ошибку, выполните `SELECT tablespace_name FROM dba_tablespaces;` и подставьте доступное табличное пространство.

> Схему объектов создаёт пользователь `FIN_XBRL`, а приложение подключается как `FIN_APP`. Миграции нужно запускать под `FIN_XBRL`, иначе `ALTER SESSION SET CURRENT_SCHEMA` не сработает.

### 1.3. Применение миграций

Файлы миграций нужно передать в контейнер. Из корня репозитория:

```powershell
docker cp Fin.Db\Migrations oracle-xe:/tmp/migrations
```

Затем запустить миграции по порядку:

```powershell
docker exec -it oracle-xe sqlplus FIN_XBRL/FinXbrl123@localhost/XEPDB1 '@/tmp/migrations/V001__schema.sql'
docker exec -it oracle-xe sqlplus FIN_XBRL/FinXbrl123@localhost/XEPDB1 '@/tmp/migrations/V002__pkg_report_build.sql'
docker exec -it oracle-xe sqlplus FIN_XBRL/FinXbrl123@localhost/XEPDB1 '@/tmp/migrations/V003__pkg_validation.sql'
docker exec -it oracle-xe sqlplus FIN_XBRL/FinXbrl123@localhost/XEPDB1 '@/tmp/migrations/V004__pkg_xbrl_export.sql'
docker exec -it oracle-xe sqlplus FIN_XBRL/FinXbrl123@localhost/XEPDB1 '@/tmp/migrations/V005__seed.sql'
```

`V005__seed.sql` добавляет тестовые данные: организацию `DEMO-BANK`, период `2025Y`, таксономию `FIN-SAMPLE` и правила валидации. Повторно его запускать нельзя, иначе появятся дубликаты.

### 1.4. Выдача прав приложению

Выполняется под `FIN_XBRL` после миграций:

```powershell
docker exec -it oracle-xe sqlplus FIN_XBRL/FinXbrl123@localhost/XEPDB1
```

```sql
BEGIN
  FOR t IN (SELECT table_name FROM user_tables) LOOP
    EXECUTE IMMEDIATE 'GRANT SELECT, INSERT, UPDATE, DELETE ON ' || t.table_name || ' TO FIN_APP';
  END LOOP;
  FOR s IN (SELECT sequence_name FROM user_sequences) LOOP
    EXECUTE IMMEDIATE 'GRANT SELECT ON ' || s.sequence_name || ' TO FIN_APP';
  END LOOP;
  FOR p IN (SELECT object_name FROM user_objects WHERE object_type = 'PACKAGE') LOOP
    EXECUTE IMMEDIATE 'GRANT EXECUTE ON ' || p.object_name || ' TO FIN_APP';
  END LOOP;
END;
/
EXIT;
```

Если в таблицах появятся новые объекты, блок нужно выполнить снова.

### 1.5. Демонстрационный отчёт

Seed не создаёт отчёты, поэтому список в клиенте будет пустым. Добавьте отчёт под `FIN_XBRL`:

```sql
INSERT INTO report (id, external_id, code, title, entity_id, period_id, taxonomy_id, status, created_by)
VALUES (
    seq_report.NEXTVAL,
    SYS_GUID(),
    'REP-2025',
    'Demo report 2025',
    (SELECT id FROM entity   WHERE code = 'DEMO-BANK'),
    (SELECT id FROM period   WHERE code = '2025Y'),
    (SELECT id FROM taxonomy WHERE code = 'FIN-SAMPLE'),
    0,
    'seed'
);
COMMIT;

SELECT id, code, title FROM report;
EXIT;
```

### 1.6. Проверка входа приложения

```powershell
docker exec -it oracle-xe sqlplus FIN_APP/FinApp123@localhost/XEPDB1
```

```sql
SELECT code, name FROM FIN_XBRL.entity;
EXIT;
```

## 2. Строка подключения

Имя строки — `FinOracle`. Она задаётся в `App.config` хостов:

| Проект | Файл |
|---|---|
| `Fin.Service.Wcf` | `Fin.Service.Wcf\App.config` |
| `Fin.Api.Rest` | `Fin.Api.Rest\App.config` |

```xml
<connectionStrings>
  <add name="FinOracle"
       connectionString="User Id=FIN_APP;Password=FinApp123;Data Source=localhost:1522/XEPDB1;"
       providerName="Oracle.ManagedDataAccess.Client" />
</connectionStrings>
```

Оба хоста должны использовать одинаковые логин и пароль. Пароль `FIN_APP` в `Fin.Api.Rest` должен совпадать с паролем в базе, иначе получите `ORA-01017`.

Строка в `Fin.Data\App.config` содержит заглушку `CHANGE_ME` и используется только при отдельном запуске библиотеки. Хосты читают свой конфиг.

Шифрование строки подключения для продакшена (`aspnet_regiis -pef connectionStrings .`) в этой версии не обязательно.

## 3. Сборка

Из корня репозитория, в Developer PowerShell (или в Rider):

```powershell
nuget restore Fin.Xbrl.sln
msbuild Fin.Xbrl.sln /p:Configuration=Debug /p:TargetFrameworkVersion=v4.7.2
```

Если `msbuild` не найден, используйте полный путь к `MSBuild.exe`, например:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" Fin.Xbrl.sln /p:Configuration=Debug
```

Ожидаемый результат: `Errors: 0` по всем проектам.

Сборка копирует `App.config` в `bin\Debug\*.exe.config`. После любого изменения конфига пересоберите решение.

## 4. Запуск

Перед запуском остановите все предыдущие процессы `Fin.Service.Wcf.exe`, `Fin.Api.Rest.exe` и `Fin.Client.Ui.exe`. Запущенные процессы блокируют DLL, и сборка не может их обновить.

Запускайте в указанном порядке.

**1. WCF-сервис (от имени администратора)**

```powershell
cd C:\путь\к\Fin.xbrl-main
.\Fin.Service.Wcf\bin\Debug\Fin.Service.Wcf.exe
```

Ожидаемый вывод: `Fin.Service.Wcf listening on net.tcp://localhost:8081/{Build,Validation,Xbrl}`.

**2. REST API (в отдельном окне)**

```powershell
.\Fin.Api.Rest\bin\Debug\Fin.Api.Rest.exe
```

Ожидаемый вывод: `Fin.Api.Rest listening at http://localhost:8080`. Swagger доступен по адресу `http://localhost:8080/swagger`.

**3. WinForms-клиент (в отдельном окне)**

```powershell
.\Fin.Client.Ui\bin\Debug\Fin.Client.Ui.exe
```

Сценарий работы: список отчётов → **Собрать** → **Валидация** → **XBRL / PDF**.

Запуск всех трёх проектов из Visual Studio или Rider: **Multiple startup projects** или Compound run configuration. Порядок старта в этом случае не гарантирован, поэтому при ошибке соединения клиента перезапустите его после WCF.

Проверка портов:

```powershell
netstat -ano | findstr "8080 8081"
```

Должны быть строки с `LISTENING`.

## 5. REST API

Базовый адрес: `http://localhost:8080`. Все маршруты начинаются с `/api/v1`.

| Метод | Маршрут | Назначение |
|---|---|---|
| `GET` | `/api/v1/reports` | Список отчётов |
| `GET` | `/api/v1/reports/{id}` | Отчёт по идентификатору |
| `POST` | `/api/v1/reports` | Создание отчёта |
| `POST` | `/api/v1/validation/{reportId}` | Запуск валидации (ответ `202 Accepted`) |
| `GET` | `/api/v1/validation/{reportId}` | Результат валидации |
| `POST` | `/api/v1/xbrl/{reportId}/export` | Генерация XBRL-экземпляра |

Пример проверки в PowerShell:

```powershell
Invoke-RestMethod http://localhost:8080/api/v1/reports
```

Должен вернуться список, содержащий `REP-2025`, если выполнен шаг 1.5.

Ошибки возвращаются в формате `ApiErrorDto` с полями `Code` и `Message`.

## 6. WCF-контракты

Пространство имён: `http://fin.xbrl/contracts/v1`.

| Адрес | Контракт | Назначение |
|---|---|---|
| `net.tcp://localhost:8081/Build` | `IBuildService` | Постановка сборки отчёта в очередь и статус задачи |
| `net.tcp://localhost:8081/Validation` | `IValidationService` | Запуск валидации и получение результатов |
| `net.tcp://localhost:8081/Xbrl` | `IXbrlService` | Выгрузка XBRL |

Привязка `NetTcpBinding` с транспортной защитой и аутентификацией Windows. Endpoint'ы задаются в коде `Fin.Service.Wcf\Program.cs`. Секция `<services>` в `App.config` не используется и должна оставаться закомментированной, иначе WCF выдаст ошибку «binding instance has already been associated».

## 7. Конфигурация

| Ключ | Где | Значение по умолчанию |
|---|---|---|
| `FinOracle` (connection string) | `App.config` хостов | `localhost:1522/XEPDB1`, пользователь `FIN_APP` |
| `Parallelism:MaxDegree` | `App.config` | `Environment.ProcessorCount` (если пусто) |
| `Wcf.BuildEndpoint`, `Wcf.ValidationEndpoint`, `Wcf.XbrlEndpoint` | `Fin.Client.Ui\App.config` | адреса на `net.tcp://localhost:8081` |
| `Rest.BaseUrl` | `Fin.Client.Ui\App.config` | `http://localhost:8080/` |
| Логи NLog | `nlog` в `App.config` хостов | файлы `logs\fin-wcf-<дата>.log` и вывод в консоль |

## 8. Тесты

```powershell
nuget restore Fin.Tests\packages.config -PackagesDirectory packages
msbuild Fin.Tests\Fin.Tests.csproj
packages\xunit.runner.console.*\tools\net472\xunit.console.exe Fin.Tests\bin\Debug\Fin.Tests.dll
```

В наборе 9 тестов: правила валидации (`ValidationEngineTests`) и генерация XBRL (`XbrlGeneratorTests`). Для запуска нужен пакет `xunit.runner.console`, он ставится отдельно, если его нет в `packages`.

## 9. Пакеты и опциональные компоненты

- Обязательные: `Oracle.ManagedDataAccess`, `NLog`, `Microsoft.Owin` / `Microsoft.AspNet.WebApi` (REST), `Swashbuckle` (Swagger), `Newtonsoft.Json`.
- `FastReport.OpenSource` (печать и PDF): если пакет не подключён, `ReportPrintService` выгружает CSV вместо PDF.
- DevExpress: в клиенте используется `DataGridView`. Ссылки на DevExpress закомментированы в `Fin.Client.Ui.csproj` и `packages.config`. Подробности в `docs/ASSUMPTIONS.md`.

## 10. Типичные ошибки

| Симптом | Причина | Решение |
|---|---|---|
| `ORA-01017: invalid username/password` | Пароль в `App.config` не совпадает с базой, либо пользователя не существует | Проверьте `sqlplus FIN_APP/...`, исправьте строку, пересоберите |
| `ORA-01045: user FIN_APP lacks CREATE SESSION` | Не выдано право входа | `GRANT CREATE SESSION TO FIN_APP;` под `FIN_XBRL`/`sysdba` |
| `ORA-01918: user 'FIN_APP' does not exist` | Пользователи не созданы | Выполнить шаг 1.2 |
| `ORA-00942` или `ORA-06550` при миграции | Миграция запущена не под `FIN_XBRL` | Запускать под `FIN_XBRL` |
| `port is already allocated` или `bind: Only one usage...` для Docker | Порт 1521 занят локальным Oracle | Использовать `-p 1522:1521` |
| `Only one usage of each socket address` при старте WCF | Порт 8081 или 8080 занят другим процессом | `netstat -ano \| findstr 8081`, завершить процесс |
| `binding instance has already been associated to listen URI` | Endpoint'ы заданы и в коде, и в `App.config` | Оставить `<services>` закомментированным |
| `MSB3061` / `MSB3027`, «file is locked by Fin.Service.Wcf.exe» | Сервис запущен во время сборки | Остановить процесс, пересобрать |
| `NOT_FOUND: Report 1 was not found` | В базе нет отчёта с таким `id` | Выполнить шаг 1.5 |
| Клиент не подключается к WCF | WCF не запущен или запущен без прав администратора | Запустить WCF от имени администратора |
| `Cannot resolve symbol 'Console'` в `App.config` | Предупреждение IDE для элементов NLog | Безвредно, можно отключить инспекцию |

## Сквозной сценарий

1. Создать отчёт (`POST /api/v1/reports` или демо-отчёт из шага 1.5).
2. Поставить сборку в очередь (`IBuildService`).
3. Запустить валидацию (`POST /api/v1/validation/{reportId}`) и получить результат (`GET`).
4. Сгенерировать XBRL (`POST /api/v1/xbrl/{reportId}/export`).
5. Выгрузить PDF через `ReportPrintService.ExportPdfAsync` (клиент: кнопка **XBRL / PDF**).

## Документация

- `docs/ASSUMPTIONS.md` — принятые допущения: NLog, WinForms MVP, FastReport.OpenSource, self-host хостов, роли Windows-групп, стратегия идемпотентности задач.
