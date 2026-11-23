using System;                                          // Action, EventHandler, Func
using System.Collections.Generic;                      // IReadOnlyList
using System.Linq;                                     // Where, ToList
using System.Threading;                                // CancellationToken
using System.Threading.Tasks;                          // Task
using Core.Abstractions;                               // ICatalogStore, INotificationSink
using Core.Domain;                                     // Product
using Core.Events;                                     // Події

namespace Core.Services;                               // простір імен сервісів

public sealed class CatalogService(ICatalogStore store, INotificationSink? sink = null)
{                                                      
    private readonly ICatalogStore _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly INotificationSink? _sink = sink;  

    public event EventHandler<CatalogChangedEventArgs>? Changed; 

    private void OnChanged(Product p, CatalogChangeKind kind, int delta) 
    {                                                  
        var args = new CatalogChangedEventArgs(p.Id, kind, delta, p.Quantity); 
        Changed?.Invoke(this, args);                   
        _sink?.Notify($"{kind,-8} {p.Id} {delta:+0;-0} → залишок {p.Quantity}");
    }                                                  

    public Product Add(string sku, string name, string unit, int quantity) 
    {                                                  
        string id = Guid.NewGuid().ToString("N")[..8]; 
        var product = Product.Create(id, sku, name, unit, quantity); 
        _store.Add(product);                           
        OnChanged(product, CatalogChangeKind.Added, quantity); 
        return product;                                
    }                                                  

    public void Activate(string id)                    
    {                                                  
        var product = _store.GetById(id) ?? throw new InvalidOperationException($"Немає запису з id={id}.");
        product.Activate();                            
        _store.Update(product);                        
    }                                                  

    public void Receive(string id, int quantity)       
    {                                                  
        var product = _store.GetById(id) ?? throw new InvalidOperationException($"Немає запису з id={id}.");
        product.RegisterArrival(quantity);             
        _store.Update(product);                        
        OnChanged(product, CatalogChangeKind.Received, quantity); 
    }                                                  

    public void Issue(string id, int quantity)         
    {                                                  
        var product = _store.GetById(id) ?? throw new InvalidOperationException($"Немає запису з id={id}.");
        product.Issue(quantity);                       
        _store.Update(product);                        
        OnChanged(product, CatalogChangeKind.Issued, -quantity); 
    }                                                  

    public IReadOnlyList<Product> All() => _store.List(); 
    public Product? Find(string id) => _store.GetById(id); 
    
    public IReadOnlyList<Product> FindAll(Func<Product, bool> predicate) 
    {                                                  
        return _store.List().Where(predicate).ToList(); 
    }                                                  

    // КРОК 4: Асинхронний імпорт
    public async Task<int> ImportAsync(ICatalogImporter importer, string path, IProgress<int>? progress = null, CancellationToken ct = default)
    {                                                  // початок ImportAsync
        // ДОДАТКОВЕ 1: Використовуємо потоковий імпорт (IAsyncEnumerable)
        int added = 0;
        // await foreach автоматично передає токен завдяки [EnumeratorCancellation]
        await foreach (var item in importer.LoadStreamAsync(path, progress, ct))
        {                                              // початок циклу
            ct.ThrowIfCancellationRequested();         // перевірка скасування
            
            // Ідемпотентність: якщо такий ID вже є, пропускаємо
            if (_store.GetById(item.Id) is not null) continue; 
            
            _store.Add(item);                          // додаємо в сховище
            OnChanged(item, CatalogChangeKind.Added, item.Quantity); // піднімаємо подію
            added++;
        }                                              // кінець циклу
        return added;                                  // повертаємо кількість доданих
    }                                                  // кінець ImportAsync
}
