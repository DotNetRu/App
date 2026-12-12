using System.Text.Json.Serialization;

namespace DotNetRu.DataStore.Audit.Services;

// Only flat rows cross the serialization boundary. The UI graph contains cycles.
internal sealed record Snapshot(
    int SchemaVersion,
    ulong RealmSchemaVersion,
    string SourceSha256,
    string AuditRevision,
    CommunityRow[] Communities,
    FriendRow[] Friends,
    MeetupRow[] Meetups,
    SessionRow[] Sessions,
    SpeakerRow[] Speakers,
    TalkRow[] Talks,
    VenueRow[] Venues);

internal sealed record CommunityRow(string Id, string Name, string City, string TimeZone, string VkUrl,
    string LogoUrl, string TwitterUrl, string TelegramChannelUrl, string TelegramChatUrl, string TimePadUrl,
    string MeetupComUrl);

internal sealed record FriendRow(string Id, string Name, string Url, string Description, string LogoSmallURL, string LogoURL);

internal sealed record MeetupRow(string Id, string Name, string CommunityId, string VenueId, string[] FriendIds,
    string[] SessionIds);

internal sealed record SessionRow(string Id, string TalkId, DateTimeOffset StartTime, DateTimeOffset EndTime);

internal sealed record SpeakerRow(string Id, string Name, string CompanyName, string CompanyUrl, string Description,
    string BlogUrl, string TwitterUrl, string GitHubUrl, string HabrUrl, string ContactsUrl, string AvatarSmallURL,
    string AvatarURL);

internal sealed record TalkRow(string Id, string Title, string Description, string CodeUrl, string SlidesUrl,
    string VideoUrl, string[] SpeakerIds, string[] SeeAlsoTalksIds);

internal sealed record VenueRow(string Id, string Name, string Address, string MapUrl);

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(Snapshot))]
internal partial class SnapshotContext : JsonSerializerContext;
