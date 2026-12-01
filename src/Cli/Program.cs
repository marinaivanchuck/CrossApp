using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Core;
using Core.Abstractions;
using Core.Configuration;
using Core.Domain;
using Core.Reports;
using Cli.Notifications;
using Core.Services;
using Core.Storage;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.Text.Encodings.Web;

Console.OutputEncoding = Encoding.UTF8;

// 1. Збираємо конфігурацію
var envName = Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") ?? "Development";
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{envName}.json", optional: true)
    .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
    .AddEnvironmentVariables(prefix: "CROSSAPP_")
    .AddCommandLine(args)
    .Build();

var options = config.Get<AppOptions>() ?? new AppOptions();

// 2. Перевірка змінної CROSSAPP_DATA_PATH
var legacyPath = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
var storage = new StorageOptions
{
    DataPath = string.IsNullOrWhiteSpace(legacyPath) ? options.Storage.DataPath : legacyPath,
    FileName = options.Storage.FileName
};

// 3. Ініціалізація сховища
string dataPath = storage.ResolveFullPath(AppContext.BaseDirectory);
ICatalogStore store = new FileCatalogStore(dataPath); // Для лаби 9 завжди використовуємо файл
var service = new CatalogService(store);

// 4. Читання Secret
var apiKey = config["Integration:ApiKey"];
string apiKeyStatus = apiKey is null ? "не заданий" : $"присутній, довжина {apiKey.Length}";

Console.WriteLine($"Файл даних : {dataPath}");
Console.WriteLine($"ApiKey     : {apiKeyStatus}");

// 5. Якщо база порожня, додамо тестових даних для демонстрації (ПЕРЕМІЩЕНО ВИЩЕ)
if (store.List().Count == 0)
{
    service.Add("SKU-901", "Цемент М400", "мішок", 40);
    service.Add("SKU-902", "Пісок", "т", 10);
    service.Add("SKU-903", "Цегла", "шт", 500);
}

// 6. Команди
var command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "report-top";

if (command == "export")
{
    var items = store.List();
    var exportOptions = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    var dtos = items.Select(p => p.ToDto()).ToList();
    var json = JsonSerializer.Serialize(dtos, exportOptions);
    
    File.WriteAllText(dataPath, json); 
    
    Console.WriteLine($"Експортовано {items.Count} записів у {Path.GetFileName(dataPath)}");
    return 0;
}

switch (command)
{
    case "report-top":
        foreach (var l in ReportService.TopByQuantity(store.List(), 5))
            Console.WriteLine($" {l.Sku,-10} {l.Name,-22} {l.Quantity,6} {l.Unit}");
        break;
    default:
        Console.WriteLine("Доступні команди: export, report-top");
        break;
}

return 0;
