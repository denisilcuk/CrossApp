# CrossApp

Наскрізний проєкт з крос-платформного програмування.

Предметна область: Склад.

Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення).

Призначення: облік залишків товарів по партіях.

## Структура solution

```text
CrossApp/
  .editorconfig, .gitattributes, .gitignore
  CrossApp.sln
  README.md
  data/                  демо-дані: sample.json, bad.json, *.csv (лабораторна 3)
  src/
    Core/                домен, інтерфейси, сервіси, звіти, конфігурація
      Abstractions/      ICatalogStore, ICatalogImporter
      Configuration/     AppOptions
      Domain/            Product
      Dto/               ProductDto, ImportResult
      Events/            CatalogChangeKind, CatalogChangedEventArgs
      Import/            ProductCsvImporter (застарілий, лабораторна 3)
      Reports/           ReportService, StockLine, GroupSummary
      Services/          CatalogService
      Storage/           InMemoryCatalogStore, FileCatalogStore, JsonCatalogImporter
      DomainException.cs, SampleData.cs
    Infrastructure/      EF Core: AppDbContext, ProductRow/BatchRow, EfCatalogStore, Migrations/
    Api/                 Minimal API: Contracts/, Endpoints/, Errors/, Program.cs
    Cli/                 консольний клієнт
    Web/                 Blazor-клієнт
  tests/
    Core.Tests/          xUnit-тести Core
```

## Архітектура

Залежності спрямовані всередину, до домену:

```text
Core           нічого з наших проєктів не використовує
Infrastructure -> Core
Api            -> Core, Infrastructure
Cli            -> Core
Web            -> лише HTTP-контракт Api (без посилань на проєкти)
Core.Tests     -> Core
```

`Core` оголошує абстракцію `ICatalogStore`, а `Infrastructure` (`EfCatalogStore`) і сам `Core` (`InMemoryCatalogStore`, `FileCatalogStore`) її реалізують. Склеює інтерфейс із реалізацією точка входу: `Api/Program.cs` через DI-контейнер, `Cli/Program.cs` вручну. Бізнес-правило «залишок не може стати від'ємним» живе в `Core/Domain/Product.cs` (`Issue`); `Api` лише перекладає `DomainException` у 409 (`Api/Errors/DomainExceptionHandler.cs`). Перевірка: `dotnet list src/Core/Core.csproj package` — пакетів немає.

Стиль коду задає `.editorconfig`; аналізатори .NET увімкнені в усіх проєктах (`AnalysisLevel` = `latest-recommended`).

```bash
dotnet format --verify-no-changes
dotnet build -warnaserror
dotnet test
```

## Запуск

```bash
dotnet build
dotnet run --project src/Cli
```

## Доменна модель та інваріанти

Сутність `Core/Domain/Product.cs` — товар на складі із залишком. Стан змінюється лише через методи `RegisterArrival` (прихід) та `Issue` (видача); конструктор приватний, створення — через фабрику `Product.Create`.

Інваріанти:

- ідентифікатор не порожній — `ArgumentException` (`Create`);
- SKU не порожній — `ArgumentException` (`Create`);
- назва не порожня — `ArgumentException` (`Create`);
- одиниця виміру не порожня — `ArgumentException` (`Create`);
- початковий залишок не від'ємний — `ArgumentOutOfRangeException` (`Create`);
- кількість приходу більша за нуль — `ArgumentOutOfRangeException` (`RegisterArrival`);
- кількість видачі більша за нуль — `ArgumentOutOfRangeException` (`Issue`);
- не можна видати більше, ніж є на залишку — `DomainException` (`Issue`; до лабораторної 8 — `InvalidOperationException`).

`ToDto()` / `FromDto()` перетворюють сутність на `ProductDto` і назад; `FromDto` викликає `Create`, тому проходить ті самі перевірки.

## Сервісний шар і сховища

Залежності: `Cli → CatalogService → ICatalogStore → InMemoryCatalogStore | FileCatalogStore`.

- `Core/Abstractions/ICatalogStore.cs` — контракт сховища: `List`, `GetById`, `Add`, `Update`, `Remove`.
- `Core/Storage/InMemoryCatalogStore.cs` — словник у пам'яті з початковими даними `SampleData`; після виходу дані зникають.
- `Core/Storage/FileCatalogStore.cs` — JSON-файл `data/catalog.json` поруч із програмою; кеш у пам'яті, запис на диск після кожної зміни.
- `Core/Services/CatalogService.cs` — операції `Add`, `Receive` (прихід), `Issue` (видача), `All`, `Find`; отримує `ICatalogStore` через конструктор.

Конкретне сховище обирається лише в `src/Cli/Program.cs` (composition root):

```bash
dotnet run --project src/Cli            # InMemoryCatalogStore
dotnet run --project src/Cli -- --file  # FileCatalogStore
```

## Доменні події

`CatalogService` оголошує подію `event EventHandler<CatalogChangedEventArgs>? Changed` і піднімає її лише після успішної зміни стану (`Added`, `Received`, `Issued`, `Removed`). `Core` не пише в консоль і не знає про лог-файл.

Підписники в `src/Cli/Program.cs`:

- локальний метод `OnCatalogChanged` — пише рядок у консоль і в `logs/app.log` поруч із програмою (`Path.Combine(AppContext.BaseDirectory, "logs", "app.log")`);
- лямбда-лічильник `(_, _) => changes++` — замикання над локальною змінною.

Після `service.Changed -= OnCatalogChanged` операції виконуються, але рядків у консолі й лозі немає. Пошук із критерієм від викликача — `service.FindAll(p => p.Quantity < 10)` (`Func<Product, bool>`).

## Звіти (LINQ)

Усі запити — у `Core/Reports/ReportService.cs`; вони приймають `IEnumerable<Product>` і повертають DTO (`StockLine`, `GroupSummary`), а не сутності.

```bash
dotnet run --project src/Cli -- report-top     # топ-5 за залишком (OrderByDescending + ThenBy(Sku))
dotnet run --project src/Cli -- report-low     # дефіцит: залишок < 10 (Where + OrderBy + Select)
dotnet run --project src/Cli -- report-groups  # групування за одиницею (GroupBy + Count + Sum)
dotnet run --project src/Cli -- report-sum     # кількість, сума, середнє, максимум
dotnet run --project src/Cli -- deferred       # демо відкладеного виконання
dotnet run --project src/Cli -- demo           # операції сервісу й події (лабораторні 5–6)
```

Прапорець `--file` перемикає на файлове сховище і не сприймається як назва звіту.

**Коли виконується запит.** `ReportService.BelowThresholdQuery` повертає ланцюжок `Where` без `ToList`, тому в момент виклику він лише описує запит. Фільтр виконується щоразу, коли результат перебирають: у демо `deferred` перший `Count()` дав 3, а після додавання до джерела товару із залишком 3 другий `Count()` дав 4, бо запит пройшов джерело заново. `ToList()` фіксує результат: після очищення джерела запит дає 0, а знімок і далі містить 4 записи. Методи звітів самі завершуються `ToList()`, тому повертають готові `IReadOnlyList`.

## Асинхронний імпорт і скасування

`JsonCatalogImporter.LoadAsync` читає JSON через `FileStream(useAsync: true)` і `JsonSerializer.DeserializeAsync`, перевіряє `CancellationToken` у циклі, а запис, що порушує інваріант, відхиляє з `DomainException` («Запис N: ...»). `CatalogService.ImportAsync` отримує імпортер параметром і пропускає записи з уже наявним id.

```bash
dotnet run --project src/Cli -- import --file                 # імпорт seed/sample.json (17 записів) у файлове сховище
dotnet run --project src/Cli -- import data/bad.json --file   # "Дані відхилено: Запис 2: ..."
dotnet run --project src/Cli -- import --file --timeout=0     # "Імпорт скасовано." (таймаут через CancelAfter)
```

Під час імпорту можна натиснути Ctrl+C: обробник `Console.CancelKeyPress` скасовує токен, і програма виводить «Імпорт скасовано.» замість stack trace.

Типи помилок:

- `DomainException` — порушення бізнес-правила: видача більша за залишок, дубль id, відсутній запис, некоректний запис у файлі імпорту;
- `ArgumentException` / `ArgumentOutOfRangeException` — некоректний аргумент методу: порожній SKU, від'ємна кількість;
- `FileNotFoundException`, `JsonException` — технічні помилки; `Cli` обробляє їх окремо.

## Конфігурація

Налаштування `Cli` читаються в порядку (пізніше джерело перекриває попереднє):
`appsettings.json` → `appsettings.{Environment}.json` → user-secrets → змінні середовища з префіксом `CROSSAPP_` → аргументи `--Ключ=значення`.
Середовище задає змінна `CROSSAPP_ENVIRONMENT` (типово `Development`). Класи налаштувань — `Core/Configuration/AppOptions.cs`.

| Ключ | Типово | Development | Production | Змінна середовища |
| --- | --- | --- | --- | --- |
| `EnvironmentName` | `Development` | `Development` | `Production` | `CROSSAPP_EnvironmentName` |
| `Logging:MinimumLevel` | `Information` | `Debug` | `Warning` | `CROSSAPP_Logging__MinimumLevel` |
| `Storage:Root` | `AppBase` | `AppBase` | `LocalAppData` | `CROSSAPP_Storage__Root` |
| `Storage:DataPath` | `data` | | | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` |
| `Storage:FileName` | `items.json` | | | `CROSSAPP_Storage__FileName` |
| `Warehouse:DefaultUnit` | `шт` | | | `CROSSAPP_Warehouse__DefaultUnit` |
| `Integration:ApiKey` | — (секрет) | user-secrets | змінна середовища | `CROSSAPP_Integration__ApiKey` |

Профілі: у Development дані лежать у `data/` поруч із програмою (`AppContext.BaseDirectory`), рівень логів `Debug`; у Production — у `%LOCALAPPDATA%\CrossApp\data` (`~/.local/share/CrossApp/data` на Linux), рівень логів `Warning`. Відносний `DataPath` завжди рахується від каталогу програми, тому запуск із кореня solution і з `src/Cli` дає той самий файл.

```bash
dotnet run --project src/Cli -- config   # показати налаштування
dotnet run --project src/Cli -- export   # записати колекцію в JSON-файл
dotnet run --project src/Cli -- import --file   # прочитати колекцію з JSON
```

Перевизначення шляху до даних:

```powershell
$env:CROSSAPP_DATA_PATH = "C:\Temp\crossapp-data"
dotnet run --project src/Cli -- export
```

```bash
CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -- export
```

Секрет `Integration:ApiKey` не зберігається в репозиторії: у `Cli.csproj` є лише `UserSecretsId`, а значення лежить у `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` (Linux/macOS: `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`). Програма друкує лише факт наявності ключа та його довжину.

```bash
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
dotnet user-secrets list --project src/Cli
```

`FileCatalogStore` пише JSON у camelCase без екранування кирилиці, атомарно: спершу у `items.json.tmp`, потім `File.Move` поверх основного файлу.

## Тести

```bash
dotnet test
```

Проєкт `tests/Core.Tests` (xUnit) посилається лише на `Core`. Тести використовують `InMemoryCatalogStore` і власний набір `TestData`; два тести імпорту пишуть тимчасовий файл у `Path.GetTempPath()` і видаляють його у `finally`.

## HTTP API

Проєкт `src/Api` (Minimal API) використовує той самий `Core`. Порт зафіксовано в `src/Api/Properties/launchSettings.json`:

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

У Development доступні OpenAPI-документ `http://localhost:5080/openapi/v1.json` і Scalar UI `http://localhost:5080/scalar/v1`. Готові запити — у `src/Api/Api.http`.

| Метод | Шлях | Тіло | Коди відповіді |
| --- | --- | --- | --- |
| GET | `/api/products` | — | 200 |
| GET | `/api/products/{id}` | — | 200, 404 |
| POST | `/api/products` | `SaveProductRequest` | 201 + `Location`, 400 |
| PUT | `/api/products/{id}` | `SaveProductRequest` | 200, 400, 404 |
| DELETE | `/api/products/{id}` | — | 204, 404 |
| GET | `/api/products/low-stock?threshold=5` | — | 200 |
| GET | `/health` | — | 200 |

```bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}'
curl -i http://localhost:5080/api/products
curl -i -X DELETE http://localhost:5080/api/products/<id>
```

Відповіді містять `Api.Contracts.ProductDto`, а не доменну сутність; імена полів — camelCase. Усі помилки мають формат ProblemDetails (RFC 9457, `application/problem+json`): 400 — валідація (`errors` за полями) або тіло, яке не розбирається; 404 — `"title": "Item not found"`; 409 — порушення бізнес-правила (`DomainException`, наприклад повторний артикул). Stack trace клієнту не віддається. Сховище зареєстроване в DI як Singleton, тому `InMemoryCatalogStore` захищене `lock`.

## База даних (EF Core + SQLite)

`Api` зберігає дані в SQLite через проєкт `src/Infrastructure` (`AppDbContext`, моделі `ProductRow` 1:N `BatchRow`, `EfCatalogStore`). `Core` не залежить від EF Core: `EfCatalogStore` реалізує той самий `ICatalogStore`, а відновлює `Product` лише через `Product.Create`. `DbContext` і сховище зареєстровані як Scoped.

Рядок підключення — ключ `ConnectionStrings:AppDb` (типово `Data Source=data/app.db`); відносний шлях рахується від каталогу проєкту `Api` (`ContentRootPath`), тому файл БД — `src/Api/data/app.db`. Перевизначення: змінна середовища `ConnectionStrings__AppDb`.

Інструмент міграцій (один раз на машину):

```bash
dotnet tool install --global dotnet-ef --version "10.*"
```

Команди:

```bash
dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
```

У Development `Api` застосовує міграції при старті. Щоб скинути БД — зупинити `Api`, видалити `src/Api/data/app.db*` і виконати `dotnet ef database update` (або `dotnet ef database drop`). Міграції зберігаються в `src/Infrastructure/Migrations` і комітяться; файли `*.db`, `*.db-shm`, `*.db-wal` — у `.gitignore`. Повторний артикул дає 409 Conflict.

## Blazor-клієнт

`src/Web` — Blazor Web App у режимі **Interactive Server**: C#-код компонентів виконується на сервері Web, браузер отримує оновлення інтерфейсу через SignalR. Web звертається до Api через типізований `HttpClient` (`Services/ProductsApiClient.cs`), не посилається на `Infrastructure` і не має рядка підключення до БД.

Запуск (два термінали, спочатку Api):

```bash
dotnet run --project src/Api --urls http://localhost:5080
dotnet run --project src/Web --urls http://localhost:5090
```

Сторінки: `http://localhost:5090/products` (список, підсвічено залишок < 10), `/products/new` (створення, POST), `/products/{id}` (редагування, GET + PUT).

| Ключ | Проєкт | Значення | Змінна середовища |
| --- | --- | --- | --- |
| `Api:BaseUrl` | Web | `http://localhost:5080` | `Api__BaseUrl` |
| `Cors:WebOrigin` | Api | `http://localhost:5090` | `Cors__WebOrigin` |

CORS-політика в Api дозволяє origin Web. У режимі Interactive Server запити до Api робить сервер Web, тому браузер їх не перевіряє; політика потрібна, якщо той самий Api викликатиме браузерний клієнт (Blazor WebAssembly) з іншого origin.

Форма показує помилки біля полів: локальні (DataAnnotations) і серверні (словник `errors` з відповіді 400). Прапорець «Надіслати без перевірки в браузері» дає змогу продемонструвати саме серверну валідацію. Конфлікт (повторний артикул, 409), відсутній запис (404) і недоступний Api показуються окремими повідомленнями.

## Запуск у Docker

Потрібні Docker Desktop або Podman із Compose. `Dockerfile` (multi-stage) збирає `Api` в образі `sdk:10.0` і копіює лише результат публікації в образ `aspnet:10.0`. `docker-compose.yml` запускає `Api` на порту 8080, передає рядок підключення змінною `ConnectionStrings__AppDb` і монтує `./data` хоста в `/app/data` контейнера, тож БД (`./data/app.db`) переживає перезапуск і видалення контейнера.

```bash
docker compose up --build        # запуск (з -d — у фоні)
docker compose ps                # стан
docker compose logs -f api       # логи
docker compose down              # зупинка (дані в ./data лишаються)
docker compose down -v           # зупинка з видаленням named volumes
```

Адреси з хоста: `http://localhost:8080/health`, `http://localhost:8080/api/products`. Scalar у контейнері вимкнений, бо там середовище Production.

- Порт 8080 на хості зайнятий — змінити ліву частину в `ports`, наприклад `"8081:8080"`; код і образ не змінюються.
- Міграції застосовуються при старті `Api` (`Database.Migrate()` у `Program.cs`), окрема команда не потрібна.
- Blazor-клієнт із хоста звертається до контейнера через `Api__BaseUrl=http://localhost:8080`; між контейнерами адреса була б `http://api:8080`.

## Формат файлу імпорту

- Кодування: UTF-8.
- Роздільник: крапка з комою (`;`).
- Колонки: `id;sku;name;unit;quantity`.
- Заголовок необов'язковий: перший рядок, що починається з `id`, пропускається.
- Порожні рядки та рядки, що починаються з `#`, ігноруються.
- `quantity` — ціле невід'ємне число.

Тестові файли:

- `data/sample.csv` — 10 коректних рядків і 3 навмисно пошкоджені (рядки 12–14).
- `data/valid.csv` — лише коректні рядки.
- `data/no-header.csv` — коректні рядки без заголовка.

## Публікація

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
dotnet publish src/Cli -c Release -r win-x64 --self-contained false
```

Обидві команди записують результат у `src/Cli/bin/Release/net10.0/win-x64/publish/`, тому перед зміною режиму каталог `src/Cli/bin/Release` слід очистити.

**Self-contained** містить застосунок разом із .NET Runtime, тому працює без встановленого .NET, але займає більше місця. **Framework-dependent** містить лише застосунок і його залежності, тому на комп'ютері має бути встановлений .NET Runtime потрібної версії.

| RID | Режим | Розмір publish | Файлів | Потрібен runtime |
| --- | --- | --- | --- | --- |
| win-x64 | self-contained | 76,85 МБ | 194 | ні |
| win-x64 | framework-dependent | 0,19 МБ | 7 | так (.NET 10) |

## Середовище

.NET SDK 10.0, Windows 11 x64
