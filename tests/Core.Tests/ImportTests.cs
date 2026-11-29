using Core.Services;
using Core.Storage;

namespace Core.Tests;

public class ImportTests
{
    [Fact] // скасування
    public async Task ImportAsync_WhenAlreadyCancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var service = new CatalogService(new InMemoryCatalogStore());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(new JsonCatalogImporter(), "any.json", cts.Token));
    }

    [Fact] // тимчасовий файл із некоректним записом -> DomainException з номером запису
    public async Task LoadAsync_WithInvalidRecord_ThrowsDomainException()
    {
        var path = Path.Combine(Path.GetTempPath(), $"crossapp-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path,
                """[{"id":"a","sku":"S-1","name":"Ok","unit":"шт","quantity":1},{"id":"b","sku":"","name":"Bad","unit":"шт","quantity":1}]""");

            var ex = await Assert.ThrowsAsync<DomainException>(
                () => new JsonCatalogImporter().LoadAsync(path));
            Assert.StartsWith("Запис 2", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact] // повторний імпорт тих самих записів нічого не додає
    public async Task ImportAsync_IsIdempotent()
    {
        var path = Path.Combine(Path.GetTempPath(), $"crossapp-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path,
                """[{"id":"a","sku":"S-1","name":"Ok","unit":"шт","quantity":1}]""");
            var service = new CatalogService(new InMemoryCatalogStore());

            Assert.Equal(1, await service.ImportAsync(new JsonCatalogImporter(), path));
            Assert.Equal(0, await service.ImportAsync(new JsonCatalogImporter(), path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
