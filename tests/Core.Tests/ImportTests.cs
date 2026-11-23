using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Core;
using Core.Services;
using Core.Storage;
using Xunit;

namespace Core.Tests;

public class ImportTests
{
    [Fact] // 5) Скасування
    public async Task ImportAsync_WhenAlreadyCancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var service = new CatalogService(new InMemoryCatalogStore());
        var importer = new JsonCatalogImporter();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(importer, "any.json", null, cts.Token));
    }

    [Fact] // 6) Зіпсований файл
    public async Task ImportAsync_WithBadData_ThrowsDomainException()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, "[ { \"id\": \"\", \"sku\": \"S\", \"name\": \"N\", \"unit\": \"u\", \"quantity\": 1 } ]");
            var service = new CatalogService(new InMemoryCatalogStore());
            var importer = new JsonCatalogImporter();

            await Assert.ThrowsAsync<DomainException>(() => service.ImportAsync(importer, path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact] // ДОДАТКОВЕ 2: Тест зв'язаних токенів (Таймаут)
    public async Task ImportAsync_WhenTimeout_ThrowsOperationCanceled()
    {
        // Створюємо штучну затримку через токен, який вже скасовано
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(10));
        using var userCts = new CancellationTokenSource();
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(userCts.Token, timeoutCts.Token);

        var path = Path.GetTempFileName();
        try
        {
            // Створюємо великий файл, щоб імпорт тривав довше за 10 мс
            var bigJson = "[" + string.Join(",", System.Linq.Enumerable.Repeat("{ \"id\": \"P-1\", \"sku\": \"S\", \"name\": \"N\", \"unit\": \"u\", \"quantity\": 1 }", 5000)) + "]";
            await File.WriteAllTextAsync(path, bigJson);

            var service = new CatalogService(new InMemoryCatalogStore());
            var importer = new JsonCatalogImporter();

            // Має впасти через таймаут
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => service.ImportAsync(importer, path, null, linkedCts.Token));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
