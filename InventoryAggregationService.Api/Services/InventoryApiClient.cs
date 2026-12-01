using System.Text.Json;
using InventoryAggregationService.Api.Models;
using Microsoft.Extensions.Options;

namespace InventoryAggregationService.Api.Services;

public sealed class InventoryApiClient(HttpClient httpClient, IOptions<InventoryApiOptions> options) : IInventoryApiClient
{
    private const int PageSize = 25;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly string apiKey = options.Value.ApiKey;

    public async Task<IReadOnlyList<InventoryRecord>> GetAllRecordsAsync(CancellationToken cancellationToken)
    {
        var firstPage = await GetPageAsync(1, cancellationToken);
        ValidatePage(firstPage, 1, expectedTotalPages: null, expectedTotalRecords: null);

        var totalPages = firstPage.TotalPages;
        var totalRecords = firstPage.TotalRecords;
        var expectedPages = totalRecords == 0 ? totalPages : (totalRecords + (long)PageSize - 1) / PageSize;
        if (totalRecords == 0 && (totalPages is not (0 or 1) || firstPage.Records!.Count != 0) ||
            totalRecords > 0 && totalPages != expectedPages)
        {
            throw new Exception("The inventory API returned inconsistent pagination totals.");
        }

        var records = new List<InventoryRecord>();
        var recordIds = new HashSet<int>();

        for (var pageNumber = 1; pageNumber <= totalPages; pageNumber++)
        {
            var page = pageNumber == 1
                ? firstPage
                : await GetPageAsync(pageNumber, cancellationToken);

            ValidatePage(page, pageNumber, totalPages, totalRecords);

            foreach (var record in page.Records!)
            {
                if (record.Category is null || record.Name is null)
                {
                    throw new Exception("The inventory API returned a record missing its name or category.");
                }

                if (!recordIds.Add(record.Id))
                {
                    throw new Exception("The inventory API returned a duplicate record ID.");
                }

                records.Add(new InventoryRecord(
                    record.Id,
                    record.Name,
                    record.Category,
                    record.Price,
                    record.Quantity,
                    record.LastUpdated));
            }
        }

        if (records.Count != totalRecords)
        {
            throw new Exception("The inventory API record count did not match its pagination metadata.");
        }

        return records;
    }

    private async Task<InventoryPageDto> GetPageAsync(int pageNumber, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/records?page={pageNumber}&pageSize={PageSize}");
            request.Headers.Add("X-API-Key", apiKey);

            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"The inventory API returned HTTP {(int)response.StatusCode}.");
            }

            var page = await response.Content.ReadFromJsonAsync<InventoryPageDto>(JsonOptions, cancellationToken);
            return page ?? throw new Exception("The inventory API returned an empty response.");
        }
        catch (HttpRequestException exception)
        {
            throw new Exception("The inventory API could not be reached.", exception);
        }
        catch (JsonException exception)
        {
            throw new Exception("The inventory API returned invalid JSON.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new Exception("The inventory API request timed out.", exception);
        }
    }

    private static void ValidatePage(
        InventoryPageDto page,
        int requestedPage,
        int? expectedTotalPages,
        int? expectedTotalRecords)
    {
        if (page.Page != requestedPage ||
            page.PageSize != PageSize ||
            page.TotalPages < 0 ||
            page.TotalRecords < 0 ||
            page.Records is null ||
            page.Records.Count > PageSize ||
            expectedTotalPages is not null && page.TotalPages != expectedTotalPages ||
            expectedTotalRecords is not null && page.TotalRecords != expectedTotalRecords)
        {
            throw new Exception("The inventory API returned inconsistent page metadata.");
        }
    }
}