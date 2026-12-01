namespace InventoryAggregationService.Api.Models;

public sealed record InventoryRecordItem(
    int Id,
    string Name,
    decimal Price,
    int Quantity,
    DateTimeOffset LastUpdated);
