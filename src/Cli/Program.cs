using System.Globalization;
using System.Text;
using System.Text.Json;
using Core;
using Core.Abstractions;
using Core.Reports;
using Core.Services;
using Core.Storage;

Console.OutputEncoding = Encoding.UTF8;

// Composition root: єдине місце, де створюються конкретні класи.
bool useFile = args.Contains("--file");
string dataPath = Path.Combine(AppContext.BaseDirectory, "data", "catalog.json");
ICatalogStore store = useFile
    ? new FileCatalogStore(dataPath)
    : new InMemoryCatalogStore(SampleData.Products());
var service = new CatalogService(store);

var positional = Array.FindAll(args, a => !a.StartsWith("--", StringComparison.Ordinal));
var command = positional.FirstOrDefault() ?? "report-top";

switch (command)
{
    case "report-top":
        Print(ReportService.TopByQuantity(service.All(), 5));
        break;
    case "report-low":
        Print(ReportService.LowStock(service.All(), 10));
        break;
    case "report-groups":
        foreach (var g in ReportService.ByUnit(service.All()))
            Console.WriteLine($" {g.Key,-4} позицій: {g.Count,3}  сумарно: {g.TotalQuantity,6}");
        break;
    case "report-sum":
        var t = ReportService.Totals(service.All());
        Console.WriteLine($" позицій {t.Items}, всього {t.Total}, середнє {t.Average:F2}, макс {t.Max}");
        break;
    case "deferred":
        Demos.Deferred(service);
        break;
    case "demo":
        Console.WriteLine($"Сховище: {store.GetType().Name}");
        Demos.Events(service);
        break;
    case "import":
        var importPath = positional.Length > 1
            ? positional[1]
            : Path.Combine(AppContext.BaseDirectory, "seed", "sample.json");
        return await ImportAsync(service, importPath, args);
    default:
        Console.WriteLine("report-top | report-low | report-groups | report-sum | deferred | demo | import [шлях] [--timeout=мс]  [--file]");
        break;
}

return 0;

static async Task<int> ImportAsync(CatalogService service, string path, string[] args)
{
    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

    // Для демонстрації таймауту: --timeout=0 скасовує імпорт одразу.
    var timeoutArg = args.FirstOrDefault(a => a.StartsWith("--timeout=", StringComparison.Ordinal));
    if (timeoutArg is not null)
        cts.CancelAfter(TimeSpan.FromMilliseconds(int.Parse(timeoutArg["--timeout=".Length..], CultureInfo.InvariantCulture)));

    try
    {
        var added = await service.ImportAsync(new JsonCatalogImporter(), path, cts.Token);
        Console.WriteLine($"Імпортовано записів: {added}");
        return 0;
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Імпорт скасовано.");
        return 2;
    }
    catch (DomainException ex)
    {
        Console.WriteLine($"Дані відхилено: {ex.Message}");
        return 3;
    }
    catch (FileNotFoundException)
    {
        Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");
        return 1;
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"Файл не є коректним JSON: {ex.Message}");
        return 4;
    }
}

static void Print(IReadOnlyList<StockLine> lines)
{
    if (lines.Count == 0)
        Console.WriteLine(" (порожньо)");
    foreach (var l in lines)
        Console.WriteLine($" {l.Sku,-10} {l.Name,-32} {l.Quantity,6} {l.Unit}");
}
