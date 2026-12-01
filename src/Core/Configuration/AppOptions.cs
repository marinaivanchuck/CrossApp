using System;
using System.IO;

namespace Core.Configuration;

public sealed class AppOptions
{
    public StorageOptions Storage { get; init; } = new();
    public string EnvironmentName { get; init; } = "Development";
}

public sealed class StorageOptions
{
    public string DataPath { get; init; } = "data";
    public string FileName { get; init; } = "items.json";

    public string ResolveFullPath(string baseDir)
    {
        // Якщо шлях абсолютний - беремо його, інакше комбінуємо з базовим
        var root = Path.IsPathRooted(DataPath) ? DataPath : Path.Combine(baseDir, DataPath);
        Directory.CreateDirectory(root); // Створюємо папку, якщо її немає
        return Path.GetFullPath(Path.Combine(root, FileName));
    }
}
