using Core.Domain;

namespace Core.Tests;

// Маленький фіксований набір, незалежний від SampleData.
internal static class TestData
{
    public static IReadOnlyList<Product> Items() =>
    [
        Product.Create("t1", "SKU-MID", "Середній", "шт", 100),
        Product.Create("t2", "SKU-LOW", "Малий", "шт", 5),
        Product.Create("t3", "SKU-BIG", "Великий", "м", 500),
        Product.Create("t4", "SKU-TINY", "Крихітний", "кг", 2),
        Product.Create("t5", "SKU-SMALL", "Невеликий", "кг", 20),
    ];
}
