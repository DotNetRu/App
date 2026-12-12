namespace DotNetRu.FeedService;

public sealed record FeedPost(
    string CommunityGroupId,
    DateTime CreatedDate,
    string Name,
    string Text,
    string Url,
    string Image,
    string ScreenName,
    int NumberOfViews = 0,
    int NumberOfLikes = 0,
    int NumberOfReposts = 0);

internal sealed class MockVkFeed : IFeedSource
{
    public string Version => "mock-v1";

    private static readonly IReadOnlyList<FeedPost> Posts =
    [
        Post("DotNetRu", new DateTime(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc),
            "Тестовая лента DotNetRu. Здесь будут появляться новости .NET-сообществ.",
            views: 42, likes: 7, reposts: 2),
        Post("SpbDotNet", new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc),
            "Тестовая запись из Петербурга. Нажмите, чтобы открыть страницу SpbDotNet.",
            views: 36, likes: 5, reposts: 1),
        Post("DotNetRu", new DateTime(2026, 12, 9, 9, 0, 0, DateTimeKind.Utc),
            "Тестовая запись. Архив докладов и встреч доступен во вкладке «Встречи».",
            views: 61, likes: 12, reposts: 3)
    ];

    public Task<IReadOnlyList<FeedPost>> GetPostsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Posts);
    }

    private static FeedPost Post(string community, DateTime date, string text, int views, int likes, int reposts)
    {
        var logo = community.ToLowerInvariant();
        return new FeedPost(
            CommunityGroupId: community,
            CreatedDate: date,
            Name: community,
            Text: text,
            Url: $"https://vk.com/{community}",
            Image: $"https://raw.githubusercontent.com/AnatolyKulakov/SpbDotNet/master/Swag/{logo}-squared-logo-bordered/{logo}-squared-logo-br-200.png",
            ScreenName: community,
            NumberOfViews: views,
            NumberOfLikes: likes,
            NumberOfReposts: reposts);
    }
}
