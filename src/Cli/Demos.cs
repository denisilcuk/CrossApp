using Core;
using Core.Domain;
using Core.Events;
using Core.Reports;
using Core.Services;

internal static class Demos
{
    // Лабораторні 5–6: операції сервісу, підписка на подію, відписка, відмови, Func-пошук.
    public static void Events(CatalogService service)
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "app.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

        // Підписник 1: локальний метод — консоль і лог-файл.
        void OnCatalogChanged(object? sender, CatalogChangedEventArgs e)
        {
            var line = $"{e.At:HH:mm:ss} {e.Kind,-8} {e.Id} {e.Delta,4:+0;-0} → залишок {e.QuantityAfter}";
            Console.WriteLine(line);
            File.AppendAllText(logPath, line + Environment.NewLine);
        }

        service.Changed += OnCatalogChanged;

        // Підписник 2: лямбда із замиканням над локальною змінною changes.
        int changes = 0;
        service.Changed += (_, _) => changes++;

        var created = service.Add("SKU-101", "Кабель UTP cat6", "м", 50);
        service.Receive(created.Id, 25);
        service.Issue(created.Id, 10);
        Console.WriteLine($"Подій отримано: {changes}");

        service.Changed -= OnCatalogChanged;
        service.Receive(created.Id, 5); // тиха операція: рядка в консолі й лозі немає
        Console.WriteLine($"Подій отримано: {changes}"); // +1 лише від лямбди-лічильника
        Console.WriteLine($"Залишок після тихої операції: {service.Find(created.Id)!.Quantity}");

        service.Changed += OnCatalogChanged;
        Console.WriteLine();
        Console.WriteLine("Сценарій відмови:");
        TryDo("від'ємний прихід", () => service.Receive(created.Id, -3));
        TryDo("неіснуючий id", () => service.Receive("no-such-id", 5));
        Console.WriteLine($"Подій отримано: {changes}");

        Console.WriteLine();
        Console.WriteLine("Дефіцит (FindAll з Func<Product, bool>, залишок < 10):");
        foreach (var p in service.FindAll(p => p.Quantity < 10))
            Console.WriteLine($" {p.Sku,-10} {p.Name,-28} {p.Quantity,5} {p.Unit}");

        Console.WriteLine();
        Console.WriteLine($"Лог: {logPath}");
    }

    // Лабораторна 7: відкладене виконання LINQ.
    public static void Deferred(CatalogService service)
    {
        // service.All() щоразу повертає новий знімок, тому джерело — локальний список.
        var source = service.All().ToList();
        var query = ReportService.BelowThresholdQuery(source, 10); // запит побудовано, не виконано

        Console.WriteLine($"Дефіцитних до змін: {query.Count()}");
        source.Add(Product.Create("tmp00001", "SKU-999", "Скоба", "шт", 3));
        Console.WriteLine($"Дефіцитних після змін: {query.Count()}"); // число інше

        var snapshot = query.ToList(); // результат зафіксовано
        source.Clear();
        Console.WriteLine($"Після очищення джерела запит дає: {query.Count()}");
        Console.WriteLine($"У знімку лишилось: {snapshot.Count}"); // не змінюється
    }

    private static void TryDo(string title, Action action)
    {
        try
        {
            action();
            Console.WriteLine($" {title}: помилки не було");
        }
        catch (Exception ex) when (ex is ArgumentException or DomainException)
        {
            Console.WriteLine($" {title}: {ex.Message}");
        }
    }
}
