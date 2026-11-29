using System.Text;
using Core;
using Core.Abstractions;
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

Console.WriteLine($"Сховище: {store.GetType().Name}");
if (useFile)
    Console.WriteLine($"Файл: {dataPath}");

var created = service.Add("SKU-101", "Кабель UTP cat6", "м", 50);
service.Receive(created.Id, 25);
service.Issue(created.Id, 10);

Console.WriteLine($"Записів у сховищі: {service.All().Count}");
foreach (var p in service.All())
    Console.WriteLine($" {p.Id,-8} {p.Sku,-10} {p.Name,-32} {p.Quantity,5} {p.Unit}");

Console.WriteLine($"Знайдено за id {created.Id}: {service.Find(created.Id)}");

Console.WriteLine();
Console.WriteLine("Сценарій відмови:");
TryDo("прихід для неіснуючого id", () => service.Receive("no-such-id", 5));
TryDo("дубль id у сховищі", () => store.Add(service.Find(created.Id)!));

static void TryDo(string title, Action action)
{
    try
    {
        action();
        Console.WriteLine($" {title}: помилки не було");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($" {title}: {ex.Message}");
    }
}
