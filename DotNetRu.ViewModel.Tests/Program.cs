using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using DotNetRu.AppUtils.Config;
using DotNetRu.Clients.Portable.Helpers;
using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.Clients.UI.Meetups;
using DotNetRu.DataStore.Audit.Services;
using Microsoft.Maui.Storage;

namespace DotNetRu.ViewModel.Tests;

internal static class Program
{
    private static async Task Main()
    {
        CheckResources();
        foreach (var culture in new[] { "ru-RU", "en-US" })
        {
            AppResources.Culture = CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            Check(AppResources.News == (culture == "ru-RU" ? "Новости" : "News"), "Language resources");
            CheckVersion();
            await CheckNewsAsync();
            CheckArchive();
            Console.WriteLine($"OK  {culture} news, subscriptions, friends, meetups, speakers and talks");
        }
    }

    private static void CheckVersion()
    {
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(1797074854).ToLocalTime();
        Check(AboutViewModel.FormatVersion("2.4.0", "1797074854") == $"2.4.0 (1797.0748.54), {timestamp:g}",
            "Version display and clipboard include grouped build and localized build time");
        Check(AboutViewModel.FormatVersion("2.4.0", "beta1") == "2.4.0 (beta.1)", "Non-numeric build");
        Check(AboutViewModel.FormatVersion("2.4.0", "253402300800") == "2.4.0 (2534.0230.0800)",
            "Out-of-range build time");
    }

    private static void CheckResources()
    {
        var ui = typeof(AppResources).Assembly;
        Check(ui.GetManifestResourceNames().Contains("DotNetRu.Clients.UI.Localization.AppResources.resources"),
            "English resource name");
        var ru = ui.GetSatelliteAssembly(CultureInfo.GetCultureInfo("ru"));
        Check(ru.GetManifestResourceNames().Contains("DotNetRu.Clients.UI.Localization.AppResources.ru.resources"),
            "Russian satellite name");
        using var placeholder = ui.GetManifestResourceStream("speaker_placeholder.png");
        Check(placeholder is { Length: > 0 }, "Speaker placeholder in UI assembly");
        using var config = typeof(AppConfig).Assembly.GetManifestResourceStream("config.json");
        using var document = JsonDocument.Parse(config);
        Check(document.RootElement.EnumerateObject().All(entry => entry.Name == nameof(AppConfig.VkontakteFunctionUrl)),
            "Only the public feed URL may be embedded");
        Check(new Uri(AppConfig.GetConfig().VkontakteFunctionUrl).AbsolutePath == "/vkontaktePosts", "Feed resource contract");
    }

    private static async Task CheckNewsAsync()
    {
        var preferences = new MemoryPreferences();
        preferences.Set("CurrentLanguage", "ru");
        preferences.Set("CommunitySubscriptions", """
            [
              {"Type":0,"IsSelected":true,"LoadedPosts":10,"Community":{"Name":"SpbDotNet"}},
              {"Type":1,"IsSelected":true,"LoadedPosts":10,"Community":{"Name":"DotNetRu"}},
              {"Type":1,"IsSelected":false,"LoadedPosts":5,"Community":{"Name":"SpbDotNet"}}
            ]
            """);

        var settings = new Settings(preferences);
        Check(settings.CurrentLanguage == Language.Russian, "Language upgrade");
        settings.CurrentLanguage = Language.English;
        Check(preferences.Get("CurrentLanguage", "") == "en", "Language persistence");
        var notifications = new List<string>();
        var subscriptions = new SubscriptionsViewModel(settings, message =>
        {
            notifications.Add(message);
            return Task.CompletedTask;
        });
        Check(subscriptions.SubscriptionItems.Count == 2 && !subscriptions.SubscriptionItems.Last().IsSelected,
            "Upgrade preserves disabled communities and removes non-VK rows");
        Check(!preferences.Get("CommunitySubscriptions", "").Contains("\"Type\":0"), "Legacy rows removed from storage");

        using var handler = new MockFeed();
        using var client = new HttpClient(handler);
        var news = new NewsViewModel(new VkontakteService(client, new Uri("https://example.test/vkontaktePosts")), settings);
        await news.LoadAsync();
        Check(!news.IsBusy && !news.SocialError && news.SocialPosts.Single().Name == "DotNetRu", "Initial load");
        news.Query = "петЕР";
        Check(news.SocialPosts.Count == 0 && news.EmptyText == AppResources.NoSearchResults, "Filtered search");
        subscriptions.SubscriptionItems.Last().IsSelected = true;
        subscriptions.SubscriptionItems.Last().LoadedPosts = 28;
        subscriptions.SaveSubscriptionsCommand.Execute(null);
        Check(notifications.Single() == AppResources.SubscriptionsSavedMessage &&
              new Settings(preferences).CommunitySubscriptions.Last().LoadedPosts == 30, "Save and relaunch");
        await news.LoadAsync();
        Check(news.SocialPosts.Single().Name == "SpbDotNet" && handler.Requests == 1, "Local subscription update");
        news.Query = "";
        Check(news.SocialPosts.Count == 2 && news.EmptyText == "", "Clear search");

        subscriptions.SubscriptionItems.Last().IsSelected = false;
        subscriptions.SaveSubscriptionsCommand.Execute(null);
        news.Query = "Петербург";
        handler.Status = HttpStatusCode.ServiceUnavailable;
        await news.LoadAsync(forceRefresh: true);
        Check(news.SocialError && !news.IsBusy && news.SocialPosts.Count == 0,
            "503 keeps retry available and removes search results from the disabled community");
        news.Query = "";
        Check(news.SocialError && news.SocialPosts.Single().Name == "DotNetRu",
            "Clearing search after a 503 shows only cached posts from selected communities");
        subscriptions.SubscriptionItems.Last().IsSelected = true;
        subscriptions.SaveSubscriptionsCommand.Execute(null);
        handler.Status = HttpStatusCode.OK;
        await news.LoadAsync(forceRefresh: true);
        Check(!news.SocialError && !news.IsBusy && news.SocialPosts.Count == 2, "Retry succeeds");

        foreach (var item in subscriptions.SubscriptionItems)
        {
            item.IsSelected = false;
        }
        subscriptions.SaveSubscriptionsCommand.Execute(null);
        await news.LoadAsync(forceRefresh: true);
        Check(news.SocialPosts.Count == 0 && news.EmptyText == AppResources.NoPosts && handler.Requests == 3,
            "Empty selection makes no network request");
        subscriptions.ResetSubscriptionsCommand.Execute(null);
        Check(notifications.Last() == AppResources.SubscriptionsResetedMessage &&
              subscriptions.SubscriptionItems.Count == OfflineArchive.Default.Communities.Count + 1 &&
              settings.CommunitySubscriptions.All(subscription => subscription.IsSelected), "Reset defaults");
        var sev = subscriptions.SubscriptionItems.Single(item => item.Model.Community.Id == "SevDotNet");
        Check(sev.City == (AppResources.Culture.Name == "ru-RU" ? "Севастополь" : "Sevastopol"),
            "The community without a logo still needs a localized city");

        handler.Pause = true;
        var pending = news.LoadAsync(forceRefresh: true);
        Check(news.IsBusy && !pending.IsCompleted, "Refresh is pending");
        await news.LoadAsync(forceRefresh: true);
        Check(handler.Requests == 4, "No overlapping requests");
        news.Cancel();
        await pending;
        Check(!news.IsBusy && !news.SocialError, "Tab change cancels pending requests");
        handler.Pause = false;
        await news.LoadAsync(forceRefresh: true);
        Check(news.SocialPosts.Count == 2, "Reload after cancel");

        preferences.Set("CommunitySubscriptions", "[]");
        var empty = new SubscriptionsViewModel(settings);
        Check(empty.SubscriptionItems.All(row => !row.IsSelected) && preferences.Get("CommunitySubscriptions", "") == "[]",
            "Opening subscriptions keeps the empty choice on disk");
    }

    private static void CheckArchive()
    {
        var archive = OfflineArchive.Default;
        var friends = new FriendsViewModel().Friends;
        Check(friends.Count == 53 && friends.Take(2).All(f => f.Id is "DotNext" or "JetBrains"), "Friend ordering");
        var friend = friends.First(f => f.Id == "DotNext");
        var details = new FriendDetailsViewModel(friend, _ => Task.CompletedTask);
        Check(details.HasLinks && details.HasMeetups && details.Meetups.Count == friend.Meetups.Count(), "Friend links");

        var groups = new MeetupsViewModel().MeetupsByMonth;
        var meetups = groups.SelectMany(group => group).ToArray();
        Check(meetups.Take(2).Select(m => m.Id).SequenceEqual(["SpbDotNet-123", "SpbDotNet-122"]) &&
              meetups.SequenceEqual(archive.Meetups.OrderByDescending(item => item.StartTime)), "Meetup grouping and order");
        Check(groups.Select(group => group.Key).Distinct().Count() == groups.Count, "Unique month headers");

        var missingVenue = new MeetupDetailsViewModel(meetups.Single(m => m.Id == "SpbDotNet-86"), null);
        Check(!missingVenue.HasVenue && !string.IsNullOrEmpty(missingVenue.MeetupTime), "Meetup without a venue");

        var speakers = new SpeakersViewModel();
        Check(speakers.Speakers.Sum(group => group.Count) == archive.Speakers.Count, "Speaker groups");
        speakers.Query = "иЛЛарионов";
        var speaker = speakers.Speakers.SelectMany(group => group).Single();
        Check(speaker.FullName == "Александр Илларионов", "Cyrillic speaker search");
        speakers.Query = string.Empty;
        Check(speakers.Speakers.Sum(group => group.Count) == archive.Speakers.Count, "Clear speaker search");
        var talks = new SpeakerDetailsViewModel(speaker).Talks;
        Check(talks.First().Id == "Heartbeat-from-Ping-to-Management", "First talk from speaker details");
        var profile = new SpeakerDetailsViewModel(archive.Speakers.Single(s => s.Id == "Vitaliy-Ezepchuk"));
        Check(profile.FollowItems.Any(link => link.Name == "@witaly_ezepchuk" &&
              link.Parameter == "https://twitter.com/witaly_ezepchuk"), "Twitter URL with a trailing slash");
        Check(profile.FollowItems.Any(link => link.Name == "Detrav" &&
              link.Parameter == "https://github.com/Detrav/"), "GitHub URL with a trailing slash");
        var talk = archive.Talks.First(t => t.Id == "Build-as-Code");
        var materials = new TalkViewModel(null, talk).SessionMaterialItems;
        Check(materials.All(item => !string.IsNullOrWhiteSpace(item.Name)) &&
              materials.Select(item => item.Parameter).ToHashSet().SetEquals([talk.PresentationUrl, talk.CodeUrl, talk.VideoUrl]),
            "Slides, code and recording URLs");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class MemoryPreferences : IPreferences
    {
        private readonly Dictionary<string, object> values = new();

        public bool ContainsKey(string key, string sharedName = null) => values.ContainsKey(key);
        public void Remove(string key, string sharedName = null) => values.Remove(key);
        public void Clear(string sharedName = null) => values.Clear();
        public void Set<T>(string key, T value, string sharedName = null) => values[key] = value;
        public T Get<T>(string key, T defaultValue, string sharedName = null) =>
            values.TryGetValue(key, out var value) ? (T)value : defaultValue;
    }

    private sealed class MockFeed : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public bool Pause { get; set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (Pause)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            const string response = """
                [
                  {"CommunityGroupId":"dotnetru","Name":"DotNetRu","Text":"Новости","CreatedDate":"2026-03-01T10:00:00Z"},
                  {"CommunityGroupId":"SpbDotNet","Name":"SpbDotNet","Text":"Петербург","CreatedDate":"2026-03-02T10:00:00Z"}
                ]
                """;
            return new HttpResponseMessage(Status)
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json")
            };
        }
    }
}
