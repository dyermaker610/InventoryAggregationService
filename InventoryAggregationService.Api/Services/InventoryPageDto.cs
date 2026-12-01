namespace InventoryAggregationService.Api.Services;

internal sealed class InventoryPageDto
{
    public InventoryPageDto() {}

    public List<InventoryRecordDto>? Records { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalPages { get; init; }

    public int TotalRecords { get; init; }
}