namespace Infrastructure.Persistence;

// Модель зберігання (не доменна сутність): публічні сетери й навігація потрібні EF Core.
public sealed class ProductRow
{
    public string Id { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; } // поточний залишок

    public List<BatchRow> Batches { get; set; } = [];
}
