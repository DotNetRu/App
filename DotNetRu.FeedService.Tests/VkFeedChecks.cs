using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging.Abstractions;

namespace DotNetRu.FeedService.Tests;

internal static class VkFeedChecks
{
    private const string ServiceKey = "test-service-key";

    public static async Task RunAsync()
    {
        var handler = new WallHandler();
        using var http = new HttpClient(handler);
        var source = new VkFeedSource(http, ServiceKey);
        var clock = new TestClock();
        var storage = new InMemoryFeedStorage();
        var cache = new FeedCache(storage, source, clock, NullLogger<FeedCache>.Instance);
        var mock = new MockVkFeed();
        var seed = new StoredFeed(clock.GetUtcNow(), await mock.GetPostsAsync(default)) { Source = mock.Version };
        await storage.WriteAsync(seed, null, default);

        handler.RegionalResponse = """{"error":{"error_code":5,"error_msg":"Authorization failed"}}""";
        Check((await cache.GetAsync(default)).Feed is null, "VK failure must not return mock or partial posts");

        clock.Advance(TimeSpan.FromSeconds(31));
        handler.RegionalResponse = RegionalWall;
        var result = await cache.GetAsync(default);
        var feed = result.Feed ?? throw new Exception("Missing VK feed");
        Check(result.Status == "REFRESH" && feed.Source == "vk-v1", "Replace the mock snapshot");
        Check(feed.Posts.Count == 2, "Post IDs are only unique within a wall");
        var post = feed.Posts.Single(p => p.CommunityGroupId == "DotNetRu");
        Check(post.Name == "DotNetRu Community" && post.ScreenName == "dotnetru", "Group profile");
        Check(post.Url == "https://vk.ru/wall-123_42" && post.Text == "Новости", "Wall link and text");
        Check(post.Image == "https://example.org/avatar.jpg" && post.PostedImage == "https://example.org/post.jpg",
            "Separate the group avatar from the attachment");
        Check(post.NumberOfViews == 15 && post.NumberOfLikes == 3 && post.NumberOfReposts == 2, "Post counts");
        var repost = feed.Posts.Single(p => p.CommunityGroupId == "SpbDotNet");
        Check(repost.Text.Contains("Встреча") && repost.Url == "https://vk.ru/wall-456_42", "Repost text and link");
        Check(repost.CreatedDate == DateTimeOffset.FromUnixTimeSeconds(1700000000).UtcDateTime &&
            repost.CreatedDate.Kind == DateTimeKind.Utc, "Use the outer post's UTC timestamp");
        Check(!JsonSerializer.Serialize(feed).Contains(ServiceKey), "Service key in feed");

        clock.Advance(TimeSpan.FromHours(1));
        const string emptyWall = """
            {"response":{"items":[],"groups":[{"id":456,"name":"SpbDotNet","screen_name":"spbdotnet"}]}}
            """;
        foreach (var response in new[] { emptyWall, """{"error":{"error_code":6}}""" })
        {
            handler.RegionalResponse = response;
            var stale = await cache.GetAsync(default);
            Check(stale.Status == "STALE" && stale.Feed == feed && await storage.ReadAsync(default) == feed,
                "A failed wall must preserve the complete snapshot");
            clock.Advance(TimeSpan.FromSeconds(31));
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class WallHandler : HttpMessageHandler
    {
        public string RegionalResponse { get; set; } = RegionalWall;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri ?? throw new Exception("Missing VK URL");
            Check(uri.GetLeftPart(UriPartial.Path) == "https://api.vk.ru/method/wall.get", "VK endpoint");
            var query = QueryHelpers.ParseQuery(uri.Query);
            Check(request.Headers.Authorization?.ToString() == $"Bearer {ServiceKey}" &&
                !query.ContainsKey("access_token") && !uri.Query.Contains(ServiceKey), "Use Bearer authentication only");
            Check(query["extended"] == "1" && query["v"] == "5.199", "VK request parameters");
            var json = query["domain"].ToString().ToLowerInvariant() switch
            {
                "dotnetru" => MainWall,
                "spbdotnet" => RegionalResponse,
                _ => throw new Exception("Unexpected wall")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    private const string MainWall = """
        {"response":{
            "groups":[{"id":123,"name":"DotNetRu Community","screen_name":"dotnetru","photo_200":"https://example.org/avatar.jpg"}],
            "items":[{"owner_id":-123,"id":42,"date":1700000001,"text":"Новости",
                "views":{"count":15},"likes":{"count":3},"reposts":{"count":2},
                "attachments":[{"type":"photo","photo":{"sizes":[{"type":"x","width":604,"height":402,"url":"https://example.org/post.jpg"}]}}]}]
        }}
        """;

    private const string RegionalWall = """
        {"response":{
            "groups":[{"id":456,"name":"SpbDotNet","screen_name":"spbdotnet","photo_200":"https://example.org/region.jpg"}],
            "items":[{"owner_id":-456,"id":42,"date":1700000000,"text":"",
                "copy_history":[{"owner_id":-789,"id":7,"date":1600000000,"text":"Встреча"}]}]
        }}
        """;
}
