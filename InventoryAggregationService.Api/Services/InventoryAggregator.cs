using InventoryAggregationService.Api.Models;

namespace InventoryAggregationService.Api.Services;

public sealed class InventoryAggregator : IInventoryAggregator
{
    public InventoryAggregationResponse Aggregate(IEnumerable<InventoryRecord> records)
    {
        var groups = new Dictionary<string, CategoryAccumulator>(StringComparer.OrdinalIgnoreCase);

        foreach (var record in records)
        {
            if (record.Quantity == 0)
            {
                continue;
            }

            var category = record.Category.Trim();
            if (!groups.TryGetValue(category, out var accumulator))
            {
                accumulator = new CategoryAccumulator(category);
                groups.Add(category, accumulator);
            }

            accumulator.Add(record);
        }

        var categories = groups.Values
            .Select(group => group.ToResult())
            .OrderBy(category => category.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(category => category.Category, StringComparer.Ordinal)
            .ToArray();

        return new InventoryAggregationResponse(categories);
    }
}
