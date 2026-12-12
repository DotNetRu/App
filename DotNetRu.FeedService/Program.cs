using DotNetRu.FeedService;

var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration.GetValue<int?>("PORT") is { } port)
{
    builder.WebHost.ConfigureKestrel(server => server.ListenAnyIP(port));
}

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);
builder.Services.AddSingleton(_ => new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
{
    Timeout = TimeSpan.FromSeconds(4)
});

var bucket = builder.Configuration["FEED_BUCKET"];
if (!string.IsNullOrWhiteSpace(bucket))
{
    builder.Services.AddSingleton<IFeedStorage>(services =>
        new YandexFeedStorage(services.GetRequiredService<HttpClient>(), bucket));
}
else if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IFeedStorage, InMemoryFeedStorage>();
}
else
{
    throw new InvalidOperationException("Set FEED_BUCKET to the private Object Storage bucket.");
}

var serviceKey = builder.Configuration["VK_SERVICE_KEY"];
if (!string.IsNullOrWhiteSpace(serviceKey))
{
    builder.Services.AddSingleton<IFeedSource>(services =>
        new VkFeedSource(services.GetRequiredService<HttpClient>(), serviceKey));
}
else if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(bucket))
{
    builder.Services.AddSingleton<IFeedSource, MockVkFeed>();
}
else
{
    throw new InvalidOperationException("Set VK_SERVICE_KEY using the VK service key in Lockbox.");
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<FeedCache>();
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/vkontaktePosts", async (FeedCache cache, HttpResponse response, CancellationToken cancellationToken) =>
{
    var result = await cache.GetAsync(cancellationToken);
    response.Headers.CacheControl = "no-store";
    response.Headers["X-Feed-Source"] = cache.Source;
    response.Headers["X-Feed-Cache"] = result.Status;
    if (result.Feed is null)
    {
        response.Headers.RetryAfter = "30";
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    response.Headers["X-Feed-Updated"] = result.Feed.UpdatedAt.ToString("O");
    return Results.Ok(result.Feed.Posts);
});

app.Run();
