namespace DotNetRu.DataStore.Audit.Models;

public sealed class TalkModel
{
    public string Id { get; init; }
    public string Title { get; init; }
    public string ShortTitle => Title;
    public string Abstract { get; init; }
    public string PresentationUrl { get; init; }
    public string VideoUrl { get; init; }
    public string CodeUrl { get; init; }
    public IReadOnlyList<SpeakerModel> Speakers { get; init; }
    public IReadOnlyList<TalkModel> SeeAlsoTalks { get; internal set; }
    public IReadOnlyList<SessionModel> Sessions { get; internal set; }
    public Uri SpeakerAvatar => Speakers.FirstOrDefault()?.AvatarSmallURL;
    public string SpeakerNames => string.Join(", ", Speakers.Select(speaker => speaker.FullName));
    public string CommunityID => Sessions.FirstOrDefault()?.Meetup.CommunityID;
    public string Haystack => $"{Title}|{SpeakerNames}";
}
