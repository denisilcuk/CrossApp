using Core.Domain;

namespace Api.Contracts;

// Вихідний контракт API: стабільний формат JSON, незалежний від внутрішньої будови Product.
public sealed record ProductDto(string Id, string Sku, string Name, string Unit, int Quantity)
{
    public static ProductDto From(Product product) =>
        new(product.Id, product.Sku, product.Name, product.Unit, product.Quantity);
}
