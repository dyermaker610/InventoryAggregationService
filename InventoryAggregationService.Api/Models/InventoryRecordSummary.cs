namespace InventoryAggregationService.Api.Models;

public sealed record InventoryRecordSummary(
    int Id,
    string Name,
    DateTimeOffset LastUpdated);
