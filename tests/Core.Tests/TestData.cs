using Core.Domain;
using System.Collections.Generic;

namespace Core.Tests;

public static class TestData
{
    public static IEnumerable<Product> Items()
    {
        var p1 = Product.Create("P-1", "SKU-SMALL", "Маленький", "шт", 5);
        var p2 = Product.Create("P-2", "SKU-MID", "Середній", "шт", 20);
        var p3 = Product.Create("P-3", "SKU-BIG", "Великий", "кг", 100);
        p1.Activate(); p2.Activate(); p3.Activate();
        return [p1, p2, p3];
    }
}
