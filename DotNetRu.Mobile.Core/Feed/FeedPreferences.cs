#nullable enable

using System.Text.Json;
using System.Text.Json.Serialization;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Models.Social;

namespace DotNetRu.Mobile.Core.Feed;

public static class FeedPreferences
{
    public static string? ReadLanguage(string? languageCode) => languageCode switch
    {
        null => null,
        "ru" => "ru",
        _ => "en"
    };

    public static List<SubscriptionModel> Defaults(IEnumerable<CommunityModel> communities)
    {
        var general = new CommunityModel
        {
            Name = "DotNetRu",
            City = "Общие",
            VkUrl = new Uri("https://vk.com/DotNetRu"),
            TelegramChannelUrl = new Uri("https://t.me/DotNetRu"),
            TelegramChatUrl = new Uri("https://t.me/DotNetRuChat")
        };
        return communities.Prepend(general).Select(community => new SubscriptionModel
        {
            Community = community,
            IsSelected = true,
            LoadedPosts = community == general ? (byte)100 : (byte)10,
            Type = SocialMediaType.Vkontakte
        }).ToList();
    }

    // Only a missing preference means first launch. Never silently subscribe users
    // who chose no communities or had only non-VK subscriptions.
    public static List<SubscriptionModel> Read(string? json, IEnumerable<CommunityModel> communities, out bool migrated)
    {
        migrated = false;
        if (json == null)
        {
            return Defaults(communities);
        }

        try
        {
            var subscriptions = JsonSerializer.Deserialize(json, FeedJson.Default.ListSubscriptionModel) ?? [];
            migrated = subscriptions.RemoveAll(item =>
                item?.Type != SocialMediaType.Vkontakte || string.IsNullOrWhiteSpace(item.Community?.Name)) > 0;
            return subscriptions;
        }
        catch (JsonException)
        {
            // Leave malformed storage untouched until an explicit reset or save.
            return [];
        }
    }

    public static string Write(IEnumerable<SubscriptionModel> subscriptions) =>
        JsonSerializer.Serialize(subscriptions.ToList(), FeedJson.Default.ListSubscriptionModel);
}

[JsonSerializable(typeof(List<SubscriptionModel>))]
[JsonSerializable(typeof(List<VkontaktePost>))]
internal partial class FeedJson : JsonSerializerContext;
