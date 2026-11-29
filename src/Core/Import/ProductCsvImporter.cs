using System.Globalization;
using System.Text;
using Core.Dto;

namespace Core.Import;

[Obsolete("Замінено JsonCatalogImporter у lab08. Лишається як приклад розбору CSV через pattern matching з lab03 (data/*.csv).")]
public static class ProductCsvImporter
{
    // Роздільник — крапка з комою: не конфліктує з комою в назвах товарів.
    private const char Separator = ';';

    public static ImportResult<ProductDto> Load(string path)
    {
        var items = new List<ProductDto>();
        var errors = new List<string>();

        string[] lines = File.ReadAllLines(path, Encoding.UTF8);

        for (int i = 0; i < lines.Length; i++)
        {
            int number = i + 1;
            string line = lines[i];

            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            if (number == 1 && line.StartsWith("id", StringComparison.OrdinalIgnoreCase))
                continue; // рядок заголовків

            switch (ParseLine(line))
            {
                case ParseOk ok:
                    items.Add(ok.Value);
                    break;
                case ParseFailed failed:
                    errors.Add($"рядок {number}: {failed.Reason}");
                    break;
            }
        }

        return new ImportResult<ProductDto>(items, errors);
    }

    private static ParseOutcome ParseLine(string line)
    {
        string[] parts = line.Split(Separator, StringSplitOptions.TrimEntries);

        return parts switch
        {
            { Length: < 5 } => new ParseFailed($"очікую 5 колонок, отримав {parts.Length}"),
            [_, "", _, _, _] or [_, _, "", _, _]
                => new ParseFailed("SKU або назва порожні"),
            [_, _, _, _, var qty] when !TryParseQuantity(qty, out _)
                => new ParseFailed($"кількість '{qty}' не є невід'ємним числом"),
            [var id, var sku, var name, var unit, var qty] when TryParseQuantity(qty, out int quantity)
                => new ParseOk(new ProductDto(id, sku, name, unit, quantity)),
            _ => new ParseFailed($"занадто багато колонок: {parts.Length}")
        };
    }

    private static bool TryParseQuantity(string text, out int quantity) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity)
        && quantity >= 0;

    private abstract record ParseOutcome;
    private sealed record ParseOk(ProductDto Value) : ParseOutcome;
    private sealed record ParseFailed(string Reason) : ParseOutcome;
}
