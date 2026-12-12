using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Utils.Helpers;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class FriendDetailsViewModel : ViewModelBase
{
    public FriendDetailsViewModel(FriendModel friendModel, Func<MeetupModel, Task> openMeetup)
    {
        FriendModel = friendModel;
        AddLink(friendModel.WebsiteUrl.StripUrlForDisplay(), friendModel.WebsiteUrl, "icon_website.png");

        if (!string.IsNullOrWhiteSpace(friendModel.TwitterUrl))
        {
            var name = friendModel.TwitterUrl.CleanUpTwitter();
            AddLink($"@{name}", "https://twitter.com/" + name, "icon_twitter.png");
        }

        if (!string.IsNullOrWhiteSpace(friendModel.FacebookProfileName))
        {
            var name = friendModel.FacebookProfileName.GetLastPartOfUrl();
            AddLink(long.TryParse(name, out _) ? "Facebook" : name, "https://facebook.com/" + name, "icon_facebook.png");
        }

        AddLink("LinkedIn", friendModel.LinkedInUrl, "icon_linkedin.png");
        Meetups = friendModel.Meetups.Select(meetup => new FriendMeetup(
            meetup.Title,
            ImageSource.FromResource(OfflineArchive.LogoResource(meetup.CommunityID), typeof(OfflineArchive).Assembly),
            new Command(async () => await openMeetup(meetup)))).ToArray();
    }

    public FriendModel FriendModel { get; }
    public List<FriendLink> FollowItems { get; } = [];
    public IReadOnlyList<FriendMeetup> Meetups { get; }
    public bool HasLinks => FollowItems.Count > 0;
    public bool HasMeetups => Meetups.Count > 0;

    private void AddLink(string name, string address, string icon)
    {
        if (Uri.TryCreate(address, UriKind.Absolute, out var link) && link.Scheme is "http" or "https")
        {
            FollowItems.Add(new FriendLink(name, icon, new Command(async () => await ExecuteLaunchBrowserAsync(link))));
        }
    }
}

public sealed record FriendLink(string Name, string Icon, ICommand OpenCommand);
public sealed record FriendMeetup(string Title, ImageSource Logo, ICommand OpenCommand);
