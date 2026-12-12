using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotNetRu.FeedService;

internal sealed class VkFeedSource(HttpClient http, string serviceKey) : IFeedSource
{
    private static readonly JsonSerializerOptions VkJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public string Version => "vk-v1";

    public async Task<IReadOnlyList<FeedPost>> GetPostsAsync(CancellationToken cancellationToken)
    {
        var walls = await Task.WhenAll(
            GetWallAsync("DotNetRu", cancellationToken),
            GetWallAsync("SpbDotNet", cancellationToken));

        // A partial refresh would evict the other community from the shared snapshot.
        if (walls.Any(wall => wall.Count == 0))
        {
            return [];
        }

        return walls.SelectMany(wall => wall)
            .DistinctBy(post => post.Url)
            .OrderByDescending(post => post.CreatedDate)
            .ToArray();
    }

    private async Task<List<FeedPost>> GetWallAsync(string community, CancellationToken cancellationToken)
    {
        var url = $"https://api.vk.ru/method/wall.get?v=5.199&domain={community}&count=10" +
            "&filter=owner&extended=1&fields=screen_name,photo_200";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<VkResult>(VkJson, cancellationToken);
        // VK also reports API errors in HTTP 200 responses. Never log the response body.
        if (result?.Error != null || result?.Response?.Items == null)
        {
            throw new JsonException("VK did not return a wall.");
        }

        var posts = new List<FeedPost>();
        foreach (var item in result.Response.Items)
        {
            if (item is not { Id: > 0, OwnerId: < 0, Date: > 0 and <= 253402300799 })
            {
                continue;
            }

            var group = result.Response.Groups?.FirstOrDefault(g => g?.Id == -item.OwnerId);
            var original = item.CopyHistory?.FirstOrDefault();
            var text = string.IsNullOrWhiteSpace(item.Text) ? original?.Text : item.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            posts.Add(new FeedPost(
                CommunityGroupId: community,
                CreatedDate: DateTimeOffset.FromUnixTimeSeconds(item.Date).UtcDateTime,
                Name: string.IsNullOrWhiteSpace(group?.Name) ? community : group.Name,
                Text: text,
                Url: $"https://vk.ru/wall{item.OwnerId}_{item.Id}",
                Image: HttpsUrl(group?.Photo200) ?? string.Empty,
                ScreenName: string.IsNullOrWhiteSpace(group?.ScreenName) ? community : group.ScreenName,
                NumberOfViews: item.Views?.Count ?? 0,
                NumberOfLikes: item.Likes?.Count ?? 0,
                NumberOfReposts: item.Reposts?.Count ?? 0,
                PostedImage: PhotoUrl(item.Attachments) ?? PhotoUrl(original?.Attachments)));
        }

        return posts;
    }

    private static string? PhotoUrl(Attachment?[]? attachments)
    {
        foreach (var attachment in attachments ?? [])
        {
            var photo = attachment?.Photo ?? attachment?.Link?.Photo;
            var size = photo?.Sizes?.Where(s => s != null && HttpsUrl(s.Url) != null)
                .MaxBy(s => s!.Width);
            if (size != null)
            {
                return size.Url;
            }
        }

        return null;
    }

    private static string? HttpsUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? value : null;

    private sealed record VkResult(Wall? Response, JsonElement? Error);
    private sealed record Wall(Post?[]? Items, Group?[]? Groups);
    private sealed record Group(long Id, string? Name, string? ScreenName,
        [property: JsonPropertyName("photo_200")] string? Photo200);
    private sealed record Post(long Id, long OwnerId, long Date, string? Text, Post?[]? CopyHistory,
        Attachment?[]? Attachments, Counter? Views, Counter? Likes, Counter? Reposts);
    private sealed record Counter(int Count);
    private sealed record Attachment(Photo? Photo, Link? Link);
    private sealed record Link(Photo? Photo);
    private sealed record Photo(Size?[]? Sizes);
    private sealed record Size(string? Url, int Width);
}
