using System.Collections.Generic;                      // IReadOnlyList, IAsyncEnumerable
using System.Threading;                                // CancellationToken
using Core.Domain;                                     // Product

namespace Core.Abstractions;                           // простір імен

public interface ICatalogImporter                      // інтерфейс для імпорту
{                                                      // початок інтерфейсу
    // Основний метод: асинхронне завантаження у пам'ять
    Task<IReadOnlyList<Product>> LoadAsync(
        string path, 
        IProgress<int>? progress = null,               // ДОДАТКОВЕ 3: прогрес
        CancellationToken ct = default);               // токен скасування

    // ДОДАТКОВЕ 1: потоковий імпорт через IAsyncEnumerable
    IAsyncEnumerable<Product> LoadStreamAsync(
        string path, 
        IProgress<int>? progress = null,
        CancellationToken ct = default);               
}                                                      // кінець інтерфейсу
