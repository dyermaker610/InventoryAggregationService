namespace InventoryAggregationService.Api.Models;

public sealed record InventoryAggregationResponse(IReadOnlyList<InventoryCategoryResult> Categories);
