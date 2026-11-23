using System;
using System.Collections.Generic;
using System.Linq;
using Core.Domain;

namespace Core.Reports;

public static class ReportService
{
    // ДОДАТКОВЕ 2: Власний метод-розширення
    public static IEnumerable<T> TopBy<T>(this IEnumerable<T> source, Func<T, int> selector, int n)
    {
        return source.OrderByDescending(selector).Take(n);
    }

    // 1) Фільтр + сортування + проєкція
    public static IReadOnlyList<StockLine> LowStock(IEnumerable<Product> source, int threshold)
    {
        return source.Where(p => p.Quantity < threshold)
            .OrderBy(p => p.Quantity).ThenBy(p => p.Sku, StringComparer.Ordinal)
            .Select(p => new StockLine(p.Sku, p.Name, p.Quantity, p.Unit))
            .ToList();
    }

    // 2) Топ-N зі стабільним порядком (ВИКОРИСТАННЯ 1)
    public static IReadOnlyList<StockLine> TopByQuantity(IEnumerable<Product> source, int n)
    {
        // Використовуємо наш кастомний TopBy, а потім додаємо ThenBy для стабільності
        return source.TopBy(p => p.Quantity, n)
            .OrderByDescending(p => p.Quantity).ThenBy(p => p.Sku, StringComparer.Ordinal)
            .Select(p => new StockLine(p.Sku, p.Name, p.Quantity, p.Unit))
            .ToList();
    }

    // ДОДАТКОВЕ 2 (ВИКОРИСТАННЯ 2): Топ-N за довжиною назви
    public static IReadOnlyList<StockLine> TopByNameLength(IEnumerable<Product> source, int n)
    {
        return source.TopBy(p => p.Name.Length, n)
            .OrderByDescending(p => p.Name.Length).ThenBy(p => p.Sku, StringComparer.Ordinal)
            .Select(p => new StockLine(p.Sku, p.Name, p.Quantity, p.Unit))
            .ToList();
    }

    // 3) Групування
    public static IReadOnlyList<GroupSummary> ByUnit(IEnumerable<Product> source)
    {
        return source.GroupBy(p => p.Unit, StringComparer.OrdinalIgnoreCase)
            .Select(g => new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Quantity)))
            .OrderByDescending(s => s.TotalQuantity)
            .ToList();
    }

    // 4) Агрегати
    public static (int Items, int Total, double Average, int Max) Totals(IEnumerable<Product> source)
    {
        var list = source.ToList();
        if (list.Count == 0) return (0, 0, 0d, 0);
        return (list.Count, list.Sum(p => p.Quantity), list.Average(p => p.Quantity), list.Max(p => p.Quantity));
    }

    // ДОДАТКОВЕ 1: Join
    public static IReadOnlyList<string> ProductsWithMovements(IEnumerable<Product> products, IEnumerable<MovementDto> movements)
    {
        return products.Join(movements, p => p.Id, m => m.ProductId,
            (p, m) => $"{p.Sku} {p.Name} → зміна: {m.Delta:+0;-0}").ToList();
    }

    // ДОДАТКОВЕ 3: Query Syntax
    public static IReadOnlyList<GroupSummary> ByUnitQuerySyntax(IEnumerable<Product> source)
    {
        var query = from product in source
                    group product by product.Unit into g
                    orderby g.Sum(p => p.Quantity) descending
                    select new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Quantity));
        return query.ToList();
    }
}