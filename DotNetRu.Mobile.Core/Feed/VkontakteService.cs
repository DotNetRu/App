using System.Net.Http.Json;
using System.Text.Json;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Mobile.Core.Feed;
using DotNetRu.Models.Social;

namespace DotNetRu.Clients.Portable.Services;

public sealed class VkontakteService(HttpClient http, Uri endpoint)
{
    private IReadOnlyList<VkontaktePost> posts = [];
    private DateTime nextForceRefresh;

    // Always request the same public feed. Neither subscriptions nor search
    // queries leave the device, even when the selection changes during a load.
    public async Task<IReadOnlyList<VkontaktePost>> GetVkPostsAsync(
        IEnumerable<SubscriptionModel> subscriptions, bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        var limits = GetLimits(subscriptions);
        if (limits.Count == 0)
        {
            return [];
        }

        if (forceRefresh || DateTime.UtcNow >= nextForceRefresh)
        {
            var response = await http.GetFromJsonAsync(endpoint, FeedJson.Default.ListVkontaktePost, cancellationToken)
                ?? throw new JsonException("Invalid VK feed.");
            posts = response.Where(post => !string.IsNullOrWhiteSpace(post?.CommunityGroupId))
                .OrderByDescending(post => post.CreatedDate).ToArray();
            nextForceRefresh = DateTime.UtcNow.AddMinutes(45);
        }

        return SelectPosts(limits);
    }

    public IReadOnlyList<VkontaktePost> GetCachedPosts(IEnumerable<SubscriptionModel> subscriptions) =>
        SelectPosts(GetLimits(subscriptions));

    private static Dictionary<string, byte> GetLimits(IEnumerable<SubscriptionModel> subscriptions) =>
        subscriptions
            .Where(item => item.Type == SocialMediaType.Vkontakte && item.IsSelected && item.LoadedPosts > 0)
            .GroupBy(item => item.Community.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Max(item => item.LoadedPosts), StringComparer.OrdinalIgnoreCase);

    private IReadOnlyList<VkontaktePost> SelectPosts(IReadOnlyDictionary<string, byte> limits) =>
        posts.Where(post => limits.ContainsKey(post.CommunityGroupId))
            .GroupBy(post => post.CommunityGroupId, StringComparer.OrdinalIgnoreCase)
            .SelectMany(group => group.Take(limits[group.Key]))
            .OrderByDescending(post => post.CreatedDate)
            .ToArray();

    public static IReadOnlyList<VkontaktePost> Search(IReadOnlyList<VkontaktePost> posts, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return posts;
        }

        var term = query.Trim();
        return posts.Where(post =>
            post.Text?.Contains(term, StringComparison.InvariantCultureIgnoreCase) == true ||
            post.Name?.Contains(term, StringComparison.InvariantCultureIgnoreCase) == true).ToArray();
    }
}
