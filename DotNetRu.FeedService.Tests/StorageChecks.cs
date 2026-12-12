using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DotNetRu.FeedService.Tests;

internal static class StorageChecks
{
    public static async Task RunAsync()
    {
        var handler = new StorageHandler();
        using var http = new HttpClient(handler);
        var storage = new YandexFeedStorage(http, "test-bucket");
        var source = new MockVkFeed();
        var posts = await source.GetPostsAsync(default);
        var feed = new StoredFeed(DateTimeOffset.UtcNow, posts) { Source = source.Version };

        Check(await storage.ReadAsync(default) is null, "Missing key should be a cache miss");
        await storage.WriteAsync(feed, null, default);
        var saved = await storage.ReadAsync(default) ?? throw new Exception("Feed was not persisted");
        Check(saved.UpdatedAt == feed.UpdatedAt && saved.Source == feed.Source && saved.Posts.SequenceEqual(posts), "JSON round trip");
        Check(saved.ETag == "\"1\"", "Preserve the quoted ETag");
        await storage.WriteAsync(saved, saved.ETag, default);
        await ExpectStatus(() => storage.WriteAsync(saved, saved.ETag, default), HttpStatusCode.PreconditionFailed);
        await ExpectStatus(() => storage.WriteAsync(feed, null, default), HttpStatusCode.PreconditionFailed);
        handler.DenyAccess = true;
        await ExpectStatus(() => storage.ReadAsync(default), HttpStatusCode.Forbidden);
    }

    private static async Task ExpectStatus(Func<Task> action, HttpStatusCode expected)
    {
        try
        {
            await action();
            throw new Exception($"Expected HTTP {(int)expected}");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == expected)
        {
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new Exception(message);
        }
    }

    private sealed class StorageHandler : HttpMessageHandler
    {
        private byte[]? body;
        private int version;
        public bool DenyAccess { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsoluteUri == "http://169.254.169.254/computeMetadata/v1/instance/service-accounts/default/token")
            {
                Check(request.Method == HttpMethod.Get && request.Headers.Authorization is null, "Unexpected metadata request");
                Check(request.Headers.GetValues("Metadata-Flavor").Single() == "Google", "Missing metadata flavor");
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"access_token":"fake-token","expires_in":3600}""", Encoding.UTF8, "application/json")
                };
            }

            Check(request.RequestUri?.AbsoluteUri == "https://storage.yandexcloud.net/test-bucket/news.json", "S3 URL");
            Check(request.Headers.Authorization?.ToString() == "Bearer fake-token" && request.Headers.Date != null, "S3 auth");
            if (DenyAccess)
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            var etag = $"\"{version}\"";
            if (request.Method == HttpMethod.Get)
            {
                if (body is null)
                {
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }

                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };
                response.Headers.ETag = new EntityTagHeaderValue(etag);
                return response;
            }

            Check(request.Method == HttpMethod.Put, "S3 write method");
            var create = request.Headers.IfNoneMatch.SingleOrDefault()?.Tag == "*";
            var match = request.Headers.IfMatch.SingleOrDefault()?.Tag;
            Check(create != (match != null), "Expected one write precondition");
            if (create ? body != null : match != etag)
            {
                return new HttpResponseMessage(HttpStatusCode.PreconditionFailed);
            }

            var content = request.Content ?? throw new Exception("Missing PUT body");
            var length = content.Headers.ContentLength;
            body = await content.ReadAsByteArrayAsync(cancellationToken);
            Check(length == body.Length && content.Headers.ContentType?.MediaType == "application/json", "S3 content headers");
            using var json = JsonDocument.Parse(body);
            Check(!json.RootElement.EnumerateObject().Any(x => x.Name.Equals("etag", StringComparison.OrdinalIgnoreCase)), "ETag in payload");
            version++;
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
