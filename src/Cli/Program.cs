using System.Text;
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

var items = service.All();
var command = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? "report-top";

switch (command)
{
    case "report-top":
        Print(ReportService.TopByQuantity(items, 5));
        break;
    case "report-low":
        Print(ReportService.LowStock(items, 10));
        break;
    case "report-groups":
        foreach (var g in ReportService.ByUnit(items))
            Console.WriteLine($" {g.Key,-4} позицій: {g.Count,3}  сумарно: {g.TotalQuantity,6}");
        break;
    case "report-sum":
        var t = ReportService.Totals(items);
        Console.WriteLine($" позицій {t.Items}, всього {t.Total}, середнє {t.Average:F2}, макс {t.Max}");
        break;
    case "deferred":
        Demos.Deferred(service);
        break;
    case "demo":
        Console.WriteLine($"Сховище: {store.GetType().Name}");
        Demos.Events(service);
        break;
    default:
        Console.WriteLine("report-top | report-low | report-groups | report-sum | deferred | demo  [--file]");
        break;
}

static void Print(IReadOnlyList<StockLine> lines)
{
    if (lines.Count == 0)
        Console.WriteLine(" (порожньо)");
    foreach (var l in lines)
        Console.WriteLine($" {l.Sku,-10} {l.Name,-32} {l.Quantity,6} {l.Unit}");
}
