using InventoryAggregationService.Api.Models;

namespace InventoryAggregationService.Api.Services;

internal sealed class CategoryAccumulator(string category)
{
    private readonly List<InventoryRecordItem> items = [];
    private InventoryRecord? mostRecentlyUpdated;

    public string Category { get; } = category;

    public decimal TotalInventoryValue { get; private set; }

    public int AvailableRecordCount { get; private set; }

    public void Add(InventoryRecord record)
    {
        TotalInventoryValue += record.Price * record.Quantity;
        AvailableRecordCount++;
        items.Add(new InventoryRecordItem(
            record.Id,
            record.Name,
            record.Price,
            record.Quantity,
            record.LastUpdated));

        if (mostRecentlyUpdated is null ||
            record.LastUpdated > mostRecentlyUpdated.LastUpdated ||
            record.LastUpdated == mostRecentlyUpdated.LastUpdated && record.Id < mostRecentlyUpdated.Id)
        {
            mostRecentlyUpdated = record;
        }
    }

    public InventoryCategoryResult ToResult()
    {
        var latest = mostRecentlyUpdated
            ?? throw new InvalidOperationException("A category accumulator must contain a record.");

        return new InventoryCategoryResult(
            Category,
            TotalInventoryValue,
            AvailableRecordCount,
            new InventoryRecordSummary(latest.Id, latest.Name, latest.LastUpdated),
            items.OrderBy(item => item.Id).ToArray());
    }
}