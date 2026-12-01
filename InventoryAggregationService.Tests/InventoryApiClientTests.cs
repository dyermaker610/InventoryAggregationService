using System.Net;
using System.Text.Json;
using InventoryAggregationService.Api.Models;
using InventoryAggregationService.Api.Services;
using Microsoft.Extensions.Options;

namespace InventoryAggregationService.Tests;

public sealed class InventoryApiClientTests
{
    [Fact]
    public async Task GetAllRecordsAsync_RetrievesEveryPageAndValidatesFinalCount()
    {
        var requests = new List<string>();
        using var httpClient = CreateClient((request, _) =>
        {
            requests.Add(request.RequestUri!.PathAndQuery);
            Assert.Equal("test-api-key", Assert.Single(request.Headers.GetValues("X-API-Key")));
            var pageNumber = requests.Count;
            var records = pageNumber == 1
                ? Enumerable.Range(1, 25).Select(CreateRecord).ToArray()
                : [CreateRecord(26)];

            return Task.FromResult(JsonResponse(new
            {
                records,
                page = pageNumber,
                pageSize = 25,
                totalPages = 2,
                totalRecords = 26
            }));
        });

        var records = await CreateApiClient(httpClient).GetAllRecordsAsync(CancellationToken.None);

        Assert.Equal(26, records.Count);
        Assert.Equal(
            new[] { "/api/records?page=1&pageSize=25", "/api/records?page=2&pageSize=25" },
            requests);
    }

    [Fact]
    public async Task GetAllRecordsAsync_ThrowsForNonSuccessStatus()
    {
        using var httpClient = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var exception = await Assert.ThrowsAsync<Exception>(
            () => CreateApiClient(httpClient).GetAllRecordsAsync(CancellationToken.None));

        Assert.Contains("HTTP 500", exception.Message);
    }

    [Fact]
    public async Task GetAllRecordsAsync_ThrowsForTransportFailure()
    {
        using var httpClient = CreateClient((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("Connection failed.")));

        await Assert.ThrowsAsync<Exception>(
            () => CreateApiClient(httpClient).GetAllRecordsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetAllRecordsAsync_ThrowsWhenCountDoesNotMatchMetadata()
    {
        using var httpClient = CreateClient((_, _) => Task.FromResult(JsonResponse(new
        {
            records = Array.Empty<object>(),
            page = 1,
            pageSize = 25,
            totalPages = 1,
            totalRecords = 1
        })));

        await Assert.ThrowsAsync<Exception>(
            () => CreateApiClient(httpClient).GetAllRecordsAsync(CancellationToken.None));
    }

    private static HttpClient CreateClient(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync)
    {
        return new HttpClient(new StubHttpMessageHandler(sendAsync))
        {
            BaseAddress = new Uri("https://inventory.test/")
        };
    }

    private static InventoryApiClient CreateApiClient(HttpClient httpClient)
    {
        return new InventoryApiClient(
            httpClient,
            Options.Create(new InventoryApiOptions { ApiKey = "test-api-key" }));
    }

    private static object CreateRecord(int id)
    {
        return new
        {
            id,
            name = $"Item {id}",
            category = "Tools",
            price = 1.5m,
            quantity = 1,
            lastUpdated = "2026-10-15T12:00:00Z"
        };
    }

    private static HttpResponseMessage JsonResponse<T>(T content)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(content))
        };
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return sendAsync(request, cancellationToken);
        }
    }
}
