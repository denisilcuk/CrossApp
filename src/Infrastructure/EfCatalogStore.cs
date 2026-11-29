using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Синхронні виклики БД — свідоме спрощення для сумісності з контрактом ICatalogStore тижня 5.
public sealed class EfCatalogStore(AppDbContext db) : ICatalogStore
{
    public IReadOnlyList<Product> List() =>
        db.Products.AsNoTracking().OrderBy(x => x.Sku)
            .AsEnumerable().Select(ToDomain).ToList();

    public Product? GetById(string id) =>
        db.Products.AsNoTracking().SingleOrDefault(x => x.Id == id) is { } row ? ToDomain(row) : null;

    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);
        db.Products.Add(ToRow(item));
        Save(item);
    }

    public void Update(Product item)
    {
        var row = db.Products.Single(x => x.Id == item.Id);
        row.Sku = item.Sku;
        row.Name = item.Name;
        row.Unit = item.Unit;
        row.Quantity = item.Quantity;
        Save(item);
    }

    public bool Remove(string id)
    {
        var row = db.Products.SingleOrDefault(x => x.Id == id);
        if (row is null)
            return false;
        db.Products.Remove(row);
        db.SaveChanges();
        return true;
    }

    // Row -> Product лише через фабрику: інваріанти перевіряються і для даних з БД.
    private static Product ToDomain(ProductRow row) =>
        Product.Create(row.Id, row.Sku, row.Name, row.Unit, row.Quantity);

    private static ProductRow ToRow(Product p) =>
        new() { Id = p.Id, Sku = p.Sku, Name = p.Name, Unit = p.Unit, Quantity = p.Quantity };

    private void Save(Product item)
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            db.ChangeTracker.Clear();
            throw new DomainException($"Не вдалося зберегти товар {item.Sku}: артикул або id уже використовується.", ex);
        }
    }
}
