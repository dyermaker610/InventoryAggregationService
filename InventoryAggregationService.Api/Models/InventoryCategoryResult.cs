namespace InventoryAggregationService.Api.Models;

public sealed record InventoryCategoryResult(
    string Category,
    decimal TotalInventoryValue,
    int AvailableRecordCount,
    InventoryRecordSummary MostRecentlyUpdated,
    IReadOnlyList<InventoryRecordItem> Items);
