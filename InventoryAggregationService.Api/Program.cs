using Microsoft.Extensions.Options;
using InventoryAggregationService.Api.Models;
using InventoryAggregationService.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services
    .AddOptions<InventoryApiOptions>()
    .Bind(builder.Configuration.GetSection(InventoryApiOptions.SectionName))
    .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri) &&
                   baseUri.Scheme == Uri.UriSchemeHttps, "InventoryApi:BaseUrl must be an absolute HTTPS URI.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), "InventoryApi:ApiKey must be configured.")
    .ValidateOnStart();

builder.Services.AddHttpClient<IInventoryApiClient, InventoryApiClient>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<InventoryApiOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false
});

builder.Services.AddSingleton<IInventoryAggregator, InventoryAggregator>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/api/inventory/categories", async (
    IInventoryApiClient inventoryApiClient,
    IInventoryAggregator inventoryAggregator,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    IReadOnlyList<InventoryRecord> records;
    try
    {
        records = await inventoryApiClient.GetAllRecordsAsync(cancellationToken);
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "Could not retrieve complete inventory dataset.");
        return Results.Problem(
            statusCode: StatusCodes.Status502BadGateway,
            title: "Inventory API request failed",
            detail: "The service could not retrieve complete inventory dataset.");
    }

    return Results.Ok(inventoryAggregator.Aggregate(records));
})
    .WithName("GetInventoryCategories")
    .WithSummary("Get inventory totals grouped by category")
    .WithDescription("Retrieves the complete inventory dataset and returns non-zero inventory totals grouped by category.")
    .Produces<InventoryAggregationResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status502BadGateway);

app.Run();