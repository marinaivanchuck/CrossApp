using System.Text.Encodings.Web;    // Потрібно для налаштування кирилиці (без \uXXXX)
using System.Text.Json;            // Потрібно для серіалізації та десеріалізації JSON
using Core.Abstractions;           // ICatalogStore (наш інтерфейс)
using Core.Domain;                 // Product (доменна сутність)
using Core.Dto;                    // ProductDto (формат для збереження)

namespace Core.Storage;

public sealed class FileCatalogStore(string path) : ICatalogStore
{
    // 1. НАЛАШТУВАННЯ JSON-СЕРІАЛІЗАТОРА (вимога лаби 9)
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,            // Гарні відступи (щоб файл можна було читати людиною)
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, // Властивості C# (Id) стають маленькими ("id")
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Зберігає кирилицю як є (без \u0426)
    };

    // 2. ПРИВАТНІ ПОЛЯ
    // Словник для швидкого пошуку за ID (швидше, ніж перебирати список)
    private readonly Dictionary<string, Product> _cache = new(StringComparer.OrdinalIgnoreCase);
    
    // Абсолютний шлях до файлу (Path.GetFullPath вирішує проблему відносних шляхів)
    private readonly string _path = Path.GetFullPath(path); 
    
    // Прапорець, чи ми вже завантажили дані з диска в пам'ять
    private bool _loaded;

    // 3. ЛІНИВЕ ЗАВАНТАЖЕННЯ (Lazy Loading)
    // Читаємо файл лише тоді, коли він справді потрібен (при першому зверненні)
    private void EnsureLoaded()
    {
        if (_loaded) return; // Якщо вже завантажили - нічого не робимо
        if (!File.Exists(_path)) { _loaded = true; return; } // Якщо файлу немає - просто ставимо прапорець
        
        // Читаємо весь текст і перетворюємо його на список DTO
        var dtos = JsonSerializer.Deserialize<List<ProductDto>>(File.ReadAllText(_path), Options) ?? [];
        
        _cache.Clear(); // Очищаємо кеш перед заповненням
        foreach (var dto in dtos)
        {
            // Перетворюємо DTO назад у доменну сутність (перевіряючи інваріанти!)
            var product = Product.FromDto(dto); 
            _cache[product.Id] = product;
        }
        _loaded = true;
    }

    // 4. АТОМАРНИЙ ЗАПИС НА ДИСК (критично важливо для лаби 9)
    private void Flush()
    {
        // Беремо всі сутності з кешу і перетворюємо їх назад у DTO
        var dtos = _cache.Values.Select(p => p.ToDto()).ToList();
        
        // Створюємо шлях до тимчасового файлу (додаємо .tmp)
        var tmp = _path + ".tmp";
        
        // Створюємо папку, якщо її раптом не існує
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        
        // 1. Спочатку записуємо дані у тимчасовий файл .tmp
        File.WriteAllText(tmp, JsonSerializer.Serialize(dtos, Options));
        
        // 2. І лише потім атомарно переміщуємо його на місце основного файлу
        // Це гарантує, що якщо програма впаде під час запису, старий файл не пошкодиться
        File.Move(tmp, _path, overwrite: true);
    }

    // 5. ЧИТАННЯ ДАНИХ (спочатку переконуємось, що дані в пам'яті)
    public IReadOnlyList<Product> List() 
    { 
        EnsureLoaded(); 
        return _cache.Values.ToList(); // Повертаємо копію, щоб зовнішній код не зміг змінити наш кеш
    }

    public Product? GetById(string id) 
    { 
        EnsureLoaded(); 
        return _cache.GetValueOrDefault(id); // Повертає null, якщо не знайдено (без винятку)
    }

    // 6. ЗМІНА ДАНИХ (спочатку змінюємо кеш, потім зберігаємо на диск)
    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item); // Захист від передачі null
        EnsureLoaded();
        
        // Перевірка на дублікат ID
        if (_cache.ContainsKey(item.Id)) 
            throw new InvalidOperationException($"Запис з id={item.Id} уже існує.");
        
        _cache.Add(item.Id, item);
        Flush(); // Зберігаємо зміни
    }

    public void Update(Product item) 
    { 
        EnsureLoaded(); 
        _cache[item.Id] = item; // Оновлюємо або додаємо
        Flush(); 
    }

    public bool Remove(string id)
    {
        EnsureLoaded();
        if (!_cache.Remove(id)) return false; // Якщо такого ID не було - повертаємо false
        Flush();
        return true;
    }

    public IReadOnlyList<Product> Search(Func<Product, bool> predicate)
    {
        EnsureLoaded();
        return _cache.Values.Where(predicate).ToList(); // Фільтруємо кеш за допомогою LINQ
    }
}