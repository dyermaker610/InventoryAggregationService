using InventoryAggregationService.Api.Models;

namespace InventoryAggregationService.Api.Services;

public interface IInventoryApiClient
{
    Task<IReadOnlyList<InventoryRecord>> GetAllRecordsAsync(CancellationToken cancellationToken);
}
