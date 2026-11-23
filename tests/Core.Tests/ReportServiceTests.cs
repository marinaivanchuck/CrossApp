using System.Linq;
using Core.Reports;
using Xunit;

namespace Core.Tests;

public class ReportServiceTests
{
    [Theory] // 3) Звіт на кількох наборах
    [InlineData(10, 1)]
    [InlineData(30, 2)]
    public void LowStock_CountsOnlyBelowThreshold(int threshold, int expected)
    {
        Assert.Equal(expected, ReportService.LowStock(TestData.Items(), threshold).Count);
    }

    [Fact] // 4) Детермінований топ-N
    public void TopByQuantity_IsDeterministic()
    {
        var result = ReportService.TopByQuantity(TestData.Items(), 2);
        Assert.Equal(new[] { "SKU-BIG", "SKU-MID" }, result.Select(r => r.Sku));
    }
}
