using Core.Domain;

namespace Core.Tests;

public class ProductTests
{
    [Theory]
    [InlineData("", "SKU-1", "Назва", "шт")]
    [InlineData("p1", " ", "Назва", "шт")]
    [InlineData("p1", "SKU-1", "", "шт")]
    [InlineData("p1", "SKU-1", "Назва", "")]
    public void Create_WithEmptyRequiredField_Throws(string id, string sku, string name, string unit) =>
        Assert.Throws<ArgumentException>(() => Product.Create(id, sku, name, unit, 1));

    [Fact]
    public void Create_WithNegativeQuantity_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create("p1", "SKU-1", "Назва", "шт", -5));

    [Fact]
    public void FromDto_RunsSameChecksAsCreate() =>
        Assert.Throws<ArgumentException>(() => Product.FromDto(new("p1", "SKU-1", "", "шт", 1)));

    [Fact]
    public void ToDto_FromDto_RoundTrip()
    {
        var product = Product.Create("p1", "sku-1", "Назва", "шт", 3);

        var restored = Product.FromDto(product.ToDto());

        Assert.Equal(product.ToDto(), restored.ToDto());
        Assert.Equal("SKU-1", restored.Sku);
    }
}
