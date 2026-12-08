# CrossApp

Наскрізний проєкт з крос-платформного програмування.

**Предметна область**: Склад.  
**Сутності**:
- Product (товар)
- StockBatch (партія)
- Warehouse (склад)
- Movement (переміщення)

**Призначення**: облік залишків товарів по партіях.

## Доменна модель

Сутності:
- **Product** (`src/Core/Domain/Product.cs`) — товар із залишком
- **Warehouse** (`src/Core/Domain/Warehouse.cs`) — склад із колекцією товарів

### Інваріанти Product

| Правило | Тип винятку | Метод |
|---|---|---|
| Ідентифікатор не порожній | ArgumentException | Create |
| SKU не порожній | ArgumentException | Create |
| Назва не порожня | ArgumentException | Create |
| Початковий залишок ≥ 0 | ArgumentOutOfRangeException | Create |
| Кількість приходу > 0 | ArgumentOutOfRangeException | RegisterArrival |
| Кількість видачі > 0 | ArgumentOutOfRangeException | Issue |
| Не можна видати більше залишку | InvalidOperationException | Issue |
| Видача лише зі стану Active | InvalidOperationException | Issue |
| Прихід заборонено зі стану Archived | InvalidOperationException | RegisterArrival |
| Перехід Draft → Active | InvalidOperationException | Activate |
| Перехід Active → Archived | InvalidOperationException | Archive |

### Інваріант Warehouse (охоплює дві сутності)

| Правило | Тип винятку | Метод |
|---|---|---|
| SKU унікальний у межах одного складу | InvalidOperationException | AddProduct |

### Принципи

- Публічного конструктора немає — лише `Create(...)`.
- Id, Sku, Name, Unit — незмінні після створення.
- Залишок — приватне поле, змінюється методами.
- Статус — `{ get; private set; }` + перевірка переходів через `switch`.
- `ToDto()` / `FromDto()` — мапінг із форматом тижня 3.
- Колекція `_products` — приватна; назовні — `IReadOnlyList`.

## Сервісний шар (лаб 5)

- **Інтерфейс:** `ICatalogStore` (`src/Core/Abstractions/ICatalogStore.cs`)
- **Реалізації:**
  - `InMemoryCatalogStore` — у пам'яті
  - `FileCatalogStore` — у JSON-файлі `data/catalog.json`
  - `CachingCatalogStore` — декоратор із кешем (додаткове 1)
- **Сервіс:** `CatalogService` (`src/Core/Services/CatalogService.cs`)
- **Фабрика:** `StoreFactory` (додаткове 3)
- **Composition Root:** `src/Cli/Program.cs`

## Запуск

У пам'яті (дані зникають після виходу):
dotnet run --project src/Cli

У файлі (дані накопичуються в `data/catalog.json`):

dotnet run --project src/Cli -- --file


## Середовище

- .NET SDK 10.0.401
- macOS Ventura 13.5 (Darwin 22.6.0) на Apple M1 (ARM64)
- RID: osx-arm64

## Розмір self-contained publish

| RID       | Розмір |
|-----------|--------|
| osx-arm64 | 83 MB  |
| linux-x64 | 79 MB  |

Публікація виконана командою:
dotnet publish src/Cli -c Release -r RID --self-contained true

## Конфігурація (лаб 9)

Проєкт використовує `appsettings.json` та `appsettings.Development.json`. 
Конфіденційні дані (секрети) зберігаються лише в `user-secrets` і не комітяться в Git.

### Таблиця ключів конфігурації

| Ключ у JSON | Опис | Значення за замовчуванням | Змінна середовища (префікс CROSSAPP_) |
|---|---|---|---|
| `Storage:DataPath` | Папка для збереження даних | `data` | `CROSSAPP_Storage__DataPath` |
| `Storage:FileName` | Ім'я файлу з даними | `items.json` | `CROSSAPP_Storage__FileName` |
| `EnvironmentName` | Назва середовища | `Development` | `CROSSAPP_EnvironmentName` |
| `Integration:ApiKey` | Секретний ключ (тільки в user-secrets) | (відсутній) | `CROSSAPP_Integration__ApiKey` |

*(Примітка: подвійне підкреслення `__` у змінних середовища замінює двокрапку `:` у вкладених ключах).*

### Перевизначення шляху через змінні середовища

Для швидкої зміни шляху передбачена спеціальна змінна `CROSSAPP_DATA_PATH` (без префікса `Storage`).

**Bash (macOS / Linux):**
```bash
export CROSSAPP_DATA_PATH="/tmp/my_custom_data"
dotnet run --project src/Cli -- export

PowerShell (Windows):

$env:CROSSAPP_DATA_PATH="C:\temp\my_custom_data"
dotnet run --project src/Cli -- export