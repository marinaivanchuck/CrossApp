using System;                                          // Exception, Progress
using System.Collections.Generic;                      // List, IAsyncEnumerable
using System.IO;                                       // FileStream
using System.Runtime.CompilerServices;                 // [EnumeratorCancellation]
using System.Text.Json;                                // JsonSerializer
using System.Threading;                                // CancellationToken
using System.Threading.Tasks;                          // Task
using Core.Abstractions;                               // ICatalogImporter
using Core.Domain;                                     // Product
using Core.Dto;                                        // ProductDto

namespace Core.Storage;                                // простір імен сховищ

public sealed class JsonCatalogImporter : ICatalogImporter
{                                                      // початок класу
    // Налаштування, щоб читати JSON незалежно від регістру (id або Id)
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<Product>> LoadAsync(string path, IProgress<int>? progress = null, CancellationToken ct = default)
    {                                                  // початок LoadAsync
        ct.ThrowIfCancellationRequested();             // перевірка ДО відкриття файлу
        
        // Відкриваємо файл асинхронно (useAsync: true)
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        
        // Читаємо JSON асинхронно і передаємо токен + налаштування
        var dtos = await JsonSerializer.DeserializeAsync<List<ProductDto>>(stream, JsonOptions, cancellationToken: ct)
            ?? throw new DomainException($"Файл {Path.GetFileName(path)} порожній або не містить списку.");

        var result = new List<Product>(dtos.Count);
        for (var i = 0; i < dtos.Count; i++)
        {                                              // початок циклу
            ct.ThrowIfCancellationRequested();         // перевірка скасування в циклі
            
            try 
            { 
                result.Add(Product.FromDto(dtos[i])); // перетворюємо DTO в домен (перевіряючи інваріанти)
            }
            catch (ArgumentException ex)               // якщо дані погані
            { 
                throw new DomainException($"Запис {i + 1}: {ex.Message}", ex); // обгортаємо в доменний виняток
            }

            // ДОДАТКОВЕ 3: звітуємо про прогрес (відсоток)
            progress?.Report((i + 1) * 100 / dtos.Count);
        }                                              // кінець циклу

        return result;
    }                                                  // кінець LoadAsync

    // ДОДАТКОВЕ 1: Потоковий імпорт
    public async IAsyncEnumerable<Product> LoadStreamAsync(
        string path, 
        IProgress<int>? progress = null, 
        [EnumeratorCancellation] CancellationToken ct = default) // атрибут дозволяє await foreach передавати токен
    {                                                  // початок LoadStreamAsync
        ct.ThrowIfCancellationRequested();             // перевірка ДО відкриття файлу
        
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        var dtos = await JsonSerializer.DeserializeAsync<List<ProductDto>>(stream, JsonOptions, cancellationToken: ct) ?? [];

        for (var i = 0; i < dtos.Count; i++)
        {                                              // початок циклу
            ct.ThrowIfCancellationRequested();         // перевіряємо скасування
            Product product;
            try 
            { 
                product = Product.FromDto(dtos[i]); 
            }
            catch (ArgumentException ex) 
            { 
                throw new DomainException($"Запис {i + 1}: {ex.Message}", ex); 
            }

            progress?.Report((i + 1) * 100 / dtos.Count); // звіт про прогрес
            yield return product;                      // віддаємо по одному (без збереження всього списку)
        }                                              // кінець циклу
    }                                                  // кінець LoadStreamAsync
}                                                      // кінець класу
