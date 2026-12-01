namespace InventoryAggregationService.Api.Services;

internal sealed class InventoryRecordDto
{
    public InventoryRecordDto() {}

    public int Id { get; init; }

    public string? Name { get; init; }

    public string? Category { get; init; }

    public decimal Price { get; init; }

    public int Quantity { get; init; }

    public DateTimeOffset LastUpdated { get; init; }
}