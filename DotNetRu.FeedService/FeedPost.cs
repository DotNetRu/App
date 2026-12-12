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
    int NumberOfReposts = 0,
    string? PostedImage = null);
