using Core.Domain;

namespace Core.Reports;

public static class ReportService
{
    // 1) фільтр + сортування + проєкція
    public static IReadOnlyList<StockLine> LowStock(IEnumerable<Product> source, int threshold) =>
        source.Where(p => p.Quantity < threshold)
            .OrderBy(p => p.Quantity).ThenBy(p => p.Sku, StringComparer.Ordinal)
            .Select(ToLine)
            .ToList();

    // 2) топ-N зі стабільним порядком: другий ключ — унікальний Sku
    public static IReadOnlyList<StockLine> TopByQuantity(IEnumerable<Product> source, int n) =>
        source.OrderByDescending(p => p.Quantity).ThenBy(p => p.Sku, StringComparer.Ordinal)
            .Take(n)
            .Select(ToLine)
            .ToList();

    // 3) групування з підрахунком і сумою
    public static IReadOnlyList<GroupSummary> ByUnit(IEnumerable<Product> source) =>
        source.GroupBy(p => p.Unit, StringComparer.OrdinalIgnoreCase)
            .Select(g => new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Quantity)))
            .OrderByDescending(s => s.TotalQuantity)
            .ThenBy(s => s.Key, StringComparer.Ordinal)
            .ToList();

    // 4) агрегати з обробкою порожньої послідовності
    public static (int Items, int Total, double Average, int Max) Totals(IEnumerable<Product> source)
    {
        var list = source.ToList();
        return list.Count == 0
            ? (0, 0, 0d, 0)
            : (list.Count, list.Sum(p => p.Quantity), list.Average(p => p.Quantity), list.Max(p => p.Quantity));
    }

    // Запит для демонстрації відкладеного виконання: повертає IEnumerable без ToList,
    // тому Where виконується лише під час перебирання (Count, foreach, ToList).
    public static IEnumerable<Product> BelowThresholdQuery(IEnumerable<Product> source, int threshold) =>
        source.Where(p => p.Quantity < threshold);

    private static StockLine ToLine(Product p) => new(p.Sku, p.Name, p.Quantity, p.Unit);
}
