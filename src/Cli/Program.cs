using System;                                          // Console, Stopwatch
using System.Collections.Generic;                      // List
using System.Diagnostics;                              // Stopwatch
using System.IO;                                       // Path
using System.Linq;                                     // LINQ
using System.Text;                                     // Encoding
using System.Threading;                                // CancellationToken
using Core;                                           
using Core.Abstractions;                               // ICatalogStore
using Core.Domain;                                     // Product
using Core.Events;                                     // Події
using Core.Reports;                                    // ReportService
using Cli.Notifications;                               // Sinks
using Core.Services;                                   // CatalogService
using Core.Storage;                                    // StoreFactory, JsonCatalogImporter

Console.OutputEncoding = Encoding.UTF8;                

// 1. Ініціалізація
ICatalogStore store = StoreFactory.Create(args);       
var fileSink = new FileSink(Path.Combine(Directory.GetCurrentDirectory(), "logs", "sink.log")); 
bool useSink = args.Contains("--sink");
var service = new CatalogService(store, useSink ? fileSink : null);

// 2. Визначаємо підкоманду
var command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "report-top";
var items = service.All();

// 3. --- БЛОК АСИНХРОННОГО ІМПОРТУ (Крок 5) ---
if (command == "import")
{
    using var cts = new CancellationTokenSource();
    
    // Обробка Ctrl+C
    Console.CancelKeyPress += (_, e) => 
    { 
        e.Cancel = true; // не вбивати програму відразу
        cts.Cancel();    // подати сигнал скасування
        Console.WriteLine("Скасування...");
    };

    // ДОДАТКОВЕ 2: Зв'язані токени (для таймауту)
    using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(2)); // таймаут 2 секунди
    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, timeoutCts.Token);
    
    // ДОДАТКОВЕ 3: Прогрес
    var progress = new Progress<int>(percent => Console.Write($"\rІмпорт: {percent}%"));

    var importer = new JsonCatalogImporter();
    string jsonPath = Path.Combine("data", "catalog.json");

    try
    {
        // Передаємо зв'язаний токен!
        int added = await service.ImportAsync(importer, jsonPath, progress, linkedCts.Token);
        Console.WriteLine($"\nІмпортовано записів: {added}");
    }
    catch (OperationCanceledException) // обробляємо скасування/таймаут
    {
        Console.WriteLine($"\nІмпорт скасовано. Причина: {(timeoutCts.IsCancellationRequested ? "Таймаут" : "Ctrl+C")}");
    }
    catch (DomainException ex) // обробляємо доменні помилки (погані дані)
    {
        Console.WriteLine($"\nДані відхилено: {ex.Message}");
    }
    catch (FileNotFoundException)
    {
        Console.WriteLine($"\nФайл не знайдено: {jsonPath}");
    }
    return 0;
}

// 4. --- БЛОК ЗВІТІВ (з 7-ї лаби) ---
switch (command)
{
    case "report-top":
        Print(ReportService.TopByQuantity(items, 5));
        break;
    case "report-top-name":
        Print(ReportService.TopByNameLength(items, 5));
        break;
    case "report-low":
        Print(ReportService.LowStock(items, 10));
        break;
    case "report-groups":
        foreach (var g in ReportService.ByUnit(items))
            Console.WriteLine($"  {g.Key,-6} позицій: {g.Count,3} сумарно: {g.TotalQuantity,6}");
        break;
    case "report-sum":
        var t = ReportService.Totals(items);
        Console.WriteLine($" позицій {t.Items}, всього {t.Total}, середнє {t.Average:F2}, макс {t.Max}");
        break;
    case "report-join":
        var movements = new List<MovementDto> { new("P-001", 50), new("P-004", -10), new("P-011", 8) };
        foreach (var line in ReportService.ProductsWithMovements(items, movements))
            Console.WriteLine($"  {line}");
        break;
    case "report-query-syntax":
        foreach (var g in ReportService.ByUnitQuerySyntax(items))
            Console.WriteLine($"  {g.Key,-6} позицій: {g.Count,3} сумарно: {g.TotalQuantity,6}");
        break;
    case "demo-deferred":
        Console.WriteLine("=== Демо відкладеного виконання ===");
        var source = items.ToList(); 
        var query = source.Where(p => p.Quantity < 10); 
        Console.WriteLine($"Дефіцитних до змін: {query.Count()}"); 
        source.Add(Product.Create("tmp00001", "SKU-999", "Скоба", "шт", 3)); 
        Console.WriteLine($"Дефіцитних після змін: {query.Count()}"); 
        var snapshot = query.ToList(); 
        source.Clear(); 
        Console.WriteLine($"У знімку лишилось: {snapshot.Count}"); 
        break;
    case "demo-stopwatch":
        Console.WriteLine("=== Додаткове 4: Порівняння швидкості ===");
        var largeData = Enumerable.Range(1, 100_000).Select(i => Product.Create($"ID{i}", $"SKU-{i}", $"Товар {i}", "шт", i % 100)).ToList();
        var sw = Stopwatch.StartNew();
        var result1 = largeData.Where(p => p.Quantity < 100).ToList(); 
        sw.Stop();
        Console.WriteLine($"З ToList: {sw.ElapsedMilliseconds} мс, знайдено {result1.Count}");
        sw.Restart();
        var query2 = largeData.Where(p => p.Quantity < 100); 
        int count = 0; foreach (var p in query2) count++; 
        sw.Stop();
        Console.WriteLine($"Без ToList: {sw.ElapsedMilliseconds} мс, знайдено {count}");
        break;
    default:
        Console.WriteLine("Доступні команди:");
        Console.WriteLine("  report-top | report-top-name | report-low | report-groups | report-sum");
        Console.WriteLine("  report-join | report-query-syntax | demo-deferred | demo-stopwatch | import");
        break;
}

return 0;

static void Print(IReadOnlyList<StockLine> lines)
{                                                      
    foreach (var l in lines)
        Console.WriteLine($" {l.Sku,-10} {l.Name,-30} {l.Quantity,6} {l.Unit}");
}
