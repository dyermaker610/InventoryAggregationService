using InventoryAggregationService.Api.Models;

namespace InventoryAggregationService.Api.Services;

public interface IInventoryAggregator
{
    InventoryAggregationResponse Aggregate(IEnumerable<InventoryRecord> records);
}