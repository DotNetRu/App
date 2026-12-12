using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace DotNetRu.FeedService;

internal sealed class YandexFeedStorage(HttpClient http, string bucket) : IFeedStorage
{
    private const string TokenUrl = "http://169.254.169.254/computeMetadata/v1/instance/service-accounts/default/token";
    private readonly Uri objectUri = new($"https://storage.yandexcloud.net/{Uri.EscapeDataString(bucket)}/news.json");

    public async Task<StoredFeed?> ReadAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, objectUri);
        using var response = await SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var etag = response.Headers.ETag?.Tag ?? throw new HttpRequestException("Object Storage returned no ETag.");
        var feed = await response.Content.ReadFromJsonAsync<StoredFeed>(cancellationToken);
        if (feed?.Posts is null)
        {
            throw new JsonException("Invalid stored feed.");
        }

        return feed with { ETag = etag };
    }

    public async Task WriteAsync(StoredFeed feed, string? expectedETag, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, objectUri);
        // S3 needs a known Content-Length. JsonContent would use chunked transfer encoding.
        request.Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(feed, JsonSerializerOptions.Web));
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        // Another instance may have refreshed the feed since our GET.
        if (expectedETag is null)
        {
            request.Headers.IfNoneMatch.Add(EntityTagHeaderValue.Any);
        }
        else
        {
            request.Headers.IfMatch.Add(new EntityTagHeaderValue(expectedETag));
        }

        using var response = await SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var metadata = new HttpRequestMessage(HttpMethod.Get, TokenUrl);
        metadata.Headers.Add("Metadata-Flavor", "Google");
        using var response = await http.SendAsync(metadata, cancellationToken);
        response.EnsureSuccessStatusCode();
        var credentials = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        if (credentials.ValueKind != JsonValueKind.Object || !credentials.TryGetProperty("access_token", out var token) ||
            token.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(token.GetString()))
        {
            throw new JsonException("Missing service account token.");
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.GetString());
        request.Headers.Date = DateTimeOffset.UtcNow;
        return await http.SendAsync(request, cancellationToken);
    }
}
