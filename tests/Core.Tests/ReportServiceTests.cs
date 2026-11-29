using Core.Reports;

namespace Core.Tests;

public class ReportServiceTests
{
    private static readonly string[] ExpectedTopTwo = ["SKU-BIG", "SKU-MID"];

    [Theory] // звіт на кількох наборах
    [InlineData(10, 2)]
    [InlineData(1, 0)]
    [InlineData(1000, 5)]
    public void LowStock_CountsOnlyBelowThreshold(int threshold, int expected) =>
        Assert.Equal(expected, ReportService.LowStock(TestData.Items(), threshold).Count);

    [Fact] // детермінований топ-N з тижня 7
    public void TopByQuantity_IsDeterministic() =>
        Assert.Equal(ExpectedTopTwo, ReportService.TopByQuantity(TestData.Items(), 2).Select(l => l.Sku));

    [Fact]
    public void ByUnit_GroupsAndSums()
    {
        var groups = ReportService.ByUnit(TestData.Items());

        Assert.Equal(3, groups.Count);
        Assert.Equal(new GroupSummary("м", 1, 500), groups[0]);
        Assert.Contains(new GroupSummary("шт", 2, 105), groups);
    }

    [Fact] // порожнє джерело не кидає виняток
    public void Totals_OnEmptySource_ReturnsZeros() =>
        Assert.Equal((0, 0, 0d, 0), ReportService.Totals([]));
}
