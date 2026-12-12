using System.Text.Json;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.DataStore.Audit.Services;

public sealed class OfflineArchive
{
    private static readonly Lazy<OfflineArchive> Bundled = new(Load);
    private static readonly HashSet<string> Resources = new(typeof(OfflineArchive).Assembly.GetManifestResourceNames());

    public static OfflineArchive Default => Bundled.Value;

    public string SourceSha256 { get; }
    public string AuditRevision { get; }
    public IReadOnlyList<CommunityModel> Communities { get; }
    public IReadOnlyList<FriendModel> Friends { get; }
    public IReadOnlyList<MeetupModel> Meetups { get; }
    public IReadOnlyList<SessionModel> Sessions { get; }
    public IReadOnlyList<SpeakerModel> Speakers { get; }
    public IReadOnlyList<TalkModel> Talks { get; }
    public IReadOnlyList<VenueModel> Venues { get; }

    public static string LogoResource(string communityId)
    {
        var name = communityId + ".png";
        return Resources.Contains(name) ? name : "DotNetRu.png";
    }

    private static OfflineArchive Load()
    {
        using var stream = typeof(OfflineArchive).Assembly.GetManifestResourceStream("DotNetRuOffline.json")
            ?? throw new InvalidDataException("Missing offline archive.");
        var snapshot = JsonSerializer.Deserialize(stream, SnapshotContext.Default.Snapshot);
        if (snapshot?.SchemaVersion != 1)
        {
            throw new InvalidDataException("Unsupported offline archive format.");
        }

        return new OfflineArchive(snapshot);
    }

    private OfflineArchive(Snapshot data)
    {
        SourceSha256 = data.SourceSha256;
        AuditRevision = data.AuditRevision;

        Communities = data.Communities.Select(c => new CommunityModel
        {
            Id = c.Id,
            Name = c.Name,
            City = c.City,
            VkUrl = ToUrl(c.VkUrl),
            LogoUrl = ToUrl(c.LogoUrl),
            TwitterUrl = ToUrl(c.TwitterUrl),
            TelegramChannelUrl = ToUrl(c.TelegramChannelUrl),
            TelegramChatUrl = ToUrl(c.TelegramChatUrl),
            TimePadUrl = ToUrl(c.TimePadUrl),
            MeetupComUrl = ToUrl(c.MeetupComUrl)
        }).ToArray();

        Friends = data.Friends.Select(f => new FriendModel
        {
            Id = f.Id,
            Name = f.Name,
            Description = f.Description,
            WebsiteUrl = f.Url,
            LogoSmall = ToUrl(f.LogoSmallURL),
            Logo = ToUrl(f.LogoURL)
        }).ToArray();

        Speakers = data.Speakers.Select(s => new SpeakerModel
        {
            Id = s.Id,
            FullName = s.Name,
            CompanyName = s.CompanyName,
            CompanyWebsiteUrl = s.CompanyUrl,
            Biography = s.Description,
            BlogUrl = s.BlogUrl,
            TwitterUrl = s.TwitterUrl,
            GitHubUrl = s.GitHubUrl,
            AvatarSmallURL = ToUrl(s.AvatarSmallURL),
            AvatarURL = ToUrl(s.AvatarURL)
        }).ToArray();

        Venues = data.Venues.Select(v => new VenueModel
        {
            Id = v.Id,
            Name = v.Name,
            Address = v.Address,
            MapUrl = v.MapUrl
        }).ToArray();

        var speakers = Speakers.ToDictionary(s => s.Id);
        Talks = data.Talks.Select(t => new TalkModel
        {
            Id = t.Id,
            Title = t.Title,
            ShortTitle = t.Title,
            Abstract = t.Description,
            PresentationUrl = t.SlidesUrl,
            VideoUrl = t.VideoUrl,
            CodeUrl = t.CodeUrl,
            Speakers = t.SpeakerIds.Select(id => speakers[id]).ToArray()
        }).ToArray();

        var talks = Talks.ToDictionary(t => t.Id);
        Sessions = data.Sessions.Select(s => new SessionModel
        {
            Id = s.Id,
            Talk = talks[s.TalkId],
            StartTime = s.StartTime,
            EndTime = s.EndTime
        }).ToArray();

        var sessions = Sessions.ToDictionary(s => s.Id);
        var venues = Venues.ToDictionary(v => v.Id);
        var friends = Friends.ToDictionary(f => f.Id);
        Meetups = data.Meetups.Select(m =>
        {
            var schedule = m.SessionIds.Select(id => sessions[id]).ToArray();
            return new MeetupModel
            {
                Id = m.Id,
                Title = m.Name,
                Description = m.Name,
                CommunityID = m.CommunityId,
                Venue = m.VenueId == null ? null : venues[m.VenueId],
                Friends = m.FriendIds.Select(id => friends[id]).ToArray(),
                Sessions = schedule,
                StartTime = schedule.FirstOrDefault()?.StartTime.LocalDateTime,
                EndTime = schedule.LastOrDefault()?.EndTime.LocalDateTime
            };
        }).ToArray();

        // Recreate backlinks only after every target exists. A shared row always
        // resolves to the same instance, including through related-talk cycles.
        var parents = Meetups.SelectMany(m => m.Sessions, (m, s) => (m, s)).ToDictionary(x => x.s, x => x.m);
        foreach (var session in Sessions)
        {
            session.Meetup = parents[session];
        }

        var sessionsByTalk = Sessions.ToLookup(s => s.Talk);
        foreach (var row in data.Talks)
        {
            var talk = talks[row.Id];
            talk.SeeAlsoTalks = row.SeeAlsoTalksIds.Select(id => talks[id]).ToArray();
            talk.Sessions = sessionsByTalk[talk].OrderBy(s => s.StartTime).ToArray();
        }

        var bySpeaker = Talks.SelectMany(t => t.Speakers, (t, s) => (t, s)).ToLookup(x => x.s, x => x.t);
        foreach (var speaker in Speakers)
        {
            speaker.Talks = bySpeaker[speaker].OrderByDescending(t => t.Sessions.FirstOrDefault()?.StartTime).ToArray();
        }

        var byFriend = Meetups.SelectMany(m => m.Friends, (m, f) => (m, f)).ToLookup(x => x.f, x => x.m);
        foreach (var friend in Friends)
        {
            friend.Meetups = byFriend[friend].OrderBy(m => m.StartTime).ToArray();
        }
    }

    private static Uri ToUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var url) ? url : null;
    }
}
