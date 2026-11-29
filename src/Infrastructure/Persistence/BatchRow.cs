namespace Infrastructure.Persistence;

// Партія надходження: незмінний журнал приходів товару (1 товар : N партій).
public sealed class BatchRow
{
    public int Id { get; set; }
    public string ProductId { get; set; } = "";
    public int Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }

    public ProductRow Product { get; set; } = null!;
}
