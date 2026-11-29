using Core.Events;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public class CatalogServiceTests
{
    [Fact] // інваріант: відмова і незмінний стан
    public void Receive_WithNegativeQuantity_Throws_AndKeepsState()
    {
        var store = new InMemoryCatalogStore();
        var service = new CatalogService(store);
        var p = service.Add("SKU-1", "Кабель", "м", 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => service.Receive(p.Id, -5));
        Assert.Equal(10, store.GetById(p.Id)!.Quantity);
    }

    [Fact] // бізнес-правило: перевитрата — DomainException, залишок не змінюється
    public void Issue_MoreThanStock_ThrowsDomainException_AndKeepsState()
    {
        var store = new InMemoryCatalogStore();
        var service = new CatalogService(store);
        var p = service.Add("SKU-1", "Кабель", "м", 120);

        var ex = Assert.Throws<DomainException>(() => service.Issue(p.Id, 1000));
        Assert.Contains("1000", ex.Message, StringComparison.Ordinal);
        Assert.Equal(120, store.GetById(p.Id)!.Quantity);
    }

    [Fact] // подія з тижня 6 як спосіб перевірки
    public void Add_RaisesChangedExactlyOnce()
    {
        var service = new CatalogService(new InMemoryCatalogStore());
        var events = new List<CatalogChangedEventArgs>();
        service.Changed += (_, e) => events.Add(e);

        service.Add("SKU-2", "Гвинт", "шт", 7);

        Assert.Single(events);
        Assert.Equal(CatalogChangeKind.Added, events[0].Kind);
    }

    [Fact] // операція, що впала на інваріанті, не дає події
    public void FailedReceive_DoesNotRaiseChanged()
    {
        var service = new CatalogService(new InMemoryCatalogStore());
        var p = service.Add("SKU-3", "Шуруп", "шт", 7);
        var raised = 0;
        service.Changed += (_, _) => raised++;

        Assert.Throws<ArgumentOutOfRangeException>(() => service.Receive(p.Id, 0));
        Assert.Equal(0, raised);
    }
}
