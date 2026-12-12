using System.Net;
using System.Text;
using DotNetRu.Clients.Portable.Services;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Mobile.Core.Feed;
using DotNetRu.Models.Social;

namespace DotNetRu.Mobile.Tests;

internal static partial class Program
{
    private static async Task RunFeedTests()
    {
        CommunityModel[] communities = [new() { Name = "SpbDotNet", City = "Санкт-Петербург" }];
        Check(FeedPreferences.ReadLanguage("ru") == "ru" && FeedPreferences.ReadLanguage("en") == "en" &&
              FeedPreferences.ReadLanguage(null) == null, "Saved and system languages");

        var defaults = FeedPreferences.Read(null, communities, out var migrated);
        Check(!migrated && defaults.Count == 2 && defaults[0].LoadedPosts == 100 && defaults[1].LoadedPosts == 10 &&
              defaults.All(s => s.IsSelected && s.Type == SocialMediaType.Vkontakte), "First launch defaults");

        const string xamarin = """
            [
              {"Type":0,"IsSelected":true,"LoadedPosts":50,"Community":{"Name":"DotNetRu"}},
              {"Type":1,"IsSelected":false,"LoadedPosts":15,"Community":{"Name":"DotNetRu","VkUrl":"https://vk.com/DotNetRu"}},
              {"Type":1,"IsSelected":true,"LoadedPosts":5,"Community":{"Name":"SpbDotNet","City":"Санкт-Петербург"}},
              null
            ]
            """;
        var saved = FeedPreferences.Read(xamarin, communities, out migrated);
        Check(migrated && saved.Count == 2 && !saved[0].IsSelected && saved[0].LoadedPosts == 15 &&
              saved[0].Community.VkUrl.Host == "vk.com" && saved[1].Community.City == "Санкт-Петербург", "Legacy VK preferences");
        var json = FeedPreferences.Write(saved);
        var reloaded = FeedPreferences.Read(json, communities, out migrated);
        Check(!migrated && json.Contains("\"Type\":1") && FeedPreferences.Write(reloaded) == json,
            "Repeat launch preserves numeric VK type and choices");
        Check(FeedPreferences.Read("[]", communities, out migrated).Count == 0 && !migrated, "Intentional empty selection");
        Check(FeedPreferences.Read("[{\"Type\":0}]", communities, out migrated).Count == 0 && migrated, "Only non-VK subscriptions");
        Check(FeedPreferences.Read("bad json", communities, out migrated).Count == 0 && !migrated, "No overwrite on malformed values");

        var row = new SubscriptionItemViewModel(reloaded[0], "DotNetRu", null!);
        var changes = new List<string?>();
        row.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        row.IsSelected = true;
        row.LoadedPosts = 22.8;
        Check(changes.SequenceEqual(["IsSelected", "LoadedPosts"]) && reloaded[0].IsSelected && reloaded[0].LoadedPosts == 25,
            "Subscription view model propagates checkbox and rounds fractional slider values");
        row.LoadedPosts = 101;
        Check(row.Model.LoadedPosts == 100, "Maximum slider value");
        row.LoadedPosts = -1;
        Check(row.Model.LoadedPosts == 0, "Minimum slider value");

        using var handler = new FeedHandler();
        using var client = new HttpClient(handler);
        var feed = new VkontakteService(client, new Uri("https://example.test/vkontaktePosts"));
        Check((await feed.GetVkPostsAsync([])).Count == 0 && handler.Requests == 0, "No request for empty selection");
        var selected = await feed.GetVkPostsAsync(saved);
        Check(selected.Count == 1 && selected[0].Name == "SpbDotNet", "Only selected VK communities");

        defaults[0].LoadedPosts = 1;
        var posts = await feed.GetVkPostsAsync(defaults);
        Check(handler.Requests == 1 && posts.Count == 2 && posts[0].Text == "Свежая новость" &&
              posts[1].Name == "SpbDotNet", "Re-filter cached posts locally, newest first and per-community limits");
        Check(posts[0].Image == "https://example.test/avatar.png" && posts[0].PostedImageUri?.AbsolutePath == "/image.png" &&
              posts[0].NumberOfViews == 27 && posts[0].NumberOfLikes == 3 && posts[0].NumberOfReposts == 1 &&
              posts[0].Url == "https://vk.ru/wall-2_2", "Avatar, attachment, counters and link");
        Check(VkontakteService.Search(posts, " НОВОСТЬ ").Single() == posts[0] &&
              VkontakteService.Search(posts, "spbdotnet").Single() == posts[1] &&
              VkontakteService.Search(posts, "нет").Count == 0 && VkontakteService.Search(posts, "").Count == 2,
              "Search by post or author and clear");
        defaults[1].LoadedPosts = 0;
        Check((await feed.GetVkPostsAsync(defaults)).Count == 1, "Zero limit");

        foreach (var offline in new[] { false, true })
        {
            handler.Offline = offline;
            handler.Status = HttpStatusCode.ServiceUnavailable;
            try
            {
                await feed.GetVkPostsAsync(defaults, forceRefresh: true);
                throw new InvalidOperationException("Failed refresh must report an error");
            }
            catch (HttpRequestException error)
            {
                Check(error.StatusCode == (offline ? null : HttpStatusCode.ServiceUnavailable), "Offline and 503 errors");
            }
            handler.Offline = false;
            handler.Status = HttpStatusCode.OK;
            Check((await feed.GetVkPostsAsync(defaults, forceRefresh: true)).Count == 1, "Recovery on refresh");
        }

        // Optional integration run against the local mock or the public deployment.
        if (Environment.GetEnvironmentVariable("DOTNETRU_FEED_TEST_URL") is { Length: > 0 } endpoint)
        {
            using var http = new HttpClient();
            var integration = new VkontakteService(http, new Uri(endpoint));
            var live = await integration.GetVkPostsAsync(FeedPreferences.Defaults(communities));
            Check(live.Select(post => post.CommunityGroupId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 2,
                "Integration feed includes both communities");
            Console.WriteLine($"Mobile feed received {live.Count} posts from both communities.");
        }
    }

    private sealed class FeedHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public bool Offline { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Check(request.Method == HttpMethod.Get && request.RequestUri?.PathAndQuery == "/vkontaktePosts" &&
                  request.Content == null, "PascalCase feed contract without private data");
            Requests++;
            if (Offline)
            {
                throw new HttpRequestException("Offline");
            }

            const string response = """
                [
                  {"CommunityGroupId":"DotNetRu","Text":"Old","CreatedDate":"2026-01-01T10:00:00Z"},
                  {"CommunityGroupId":"Unknown","Text":"Other","CreatedDate":"2026-01-04T10:00:00Z"},
                  {"CommunityGroupId":"spbdotnet","Name":"SpbDotNet","CreatedDate":"2026-01-02T10:00:00Z"},
                  {"CommunityGroupId":"DOTNETRU","Text":"Свежая новость","CreatedDate":"2026-01-03T10:00:00Z",
                   "Image":"https://example.test/avatar.png","PostedImage":"https://example.test/image.png",
                   "Url":"https://vk.ru/wall-2_2","NumberOfViews":27,"NumberOfLikes":3,"NumberOfReposts":1}
                ]
                """;
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json")
            });
        }
    }
}
