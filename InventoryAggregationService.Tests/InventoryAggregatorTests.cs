using InventoryAggregationService.Api.Models;
using InventoryAggregationService.Api.Services;

namespace InventoryAggregationService.Tests;

public sealed class InventoryAggregatorTests
{
    [Fact]
    public void Aggregate_ExcludesZeroQuantityAndGroupsTrimmedCategoriesIgnoringCase()
    {
        var records = new[]
        {
            new InventoryRecord(4, "Printer", "Electronics", 10.10m, 2, DateTimeOffset.Parse("2026-10-10T12:00:00Z")),
            new InventoryRecord(3, "Scanner", " electronics ", 5m, 3, DateTimeOffset.Parse("2026-10-12T12:00:00Z")),
            new InventoryRecord(2, "Unavailable", "ELECTRONICS", 100m, 0, DateTimeOffset.Parse("2026-10-15T12:00:00Z"))
        };

        var result = new InventoryAggregator().Aggregate(records);

        var category = Assert.Single(result.Categories);
        Assert.Equal("Electronics", category.Category);
        Assert.Equal(35.20m, category.TotalInventoryValue);
        Assert.Equal(2, category.AvailableRecordCount);
        Assert.Equal(3, category.MostRecentlyUpdated.Id);
        Assert.Equal([3, 4], category.Items.Select(item => item.Id));
    }

    [Fact]
    public void Aggregate_UsesLowestIdWhenLatestTimestampsTie()
    {
        var timestamp = DateTimeOffset.Parse("2026-10-15T12:00:00Z");
        var records = new[]
        {
            new InventoryRecord(9, "Later ID", "Tools", 1m, 1, timestamp),
            new InventoryRecord(5, "Earlier ID", "Tools", 1m, 1, timestamp)
        };

        var category = Assert.Single(new InventoryAggregator().Aggregate(records).Categories);

        Assert.Equal(5, category.MostRecentlyUpdated.Id);
    }
}
