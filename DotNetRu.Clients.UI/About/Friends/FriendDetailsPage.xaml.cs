using System.Threading.Tasks;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.News;
using DotNetRu.Clients.UI.Pages.Sessions;
using DotNetRu.DataStore.Audit.Models;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetRu.Clients.UI.Pages.Friends;

public partial class FriendDetailsPage
{
    public FriendDetailsPage(FriendModel friend)
    {
        InitializeComponent();
        BindingContext = new FriendDetailsViewModel(friend, OpenMeetupAsync);
    }

    private Task OpenMeetupAsync(MeetupModel meetup)
    {
        var calendar = Handler.MauiContext.Services.GetRequiredService<CalendarService>();
        return NavigationService.PushAsync(Navigation, new MeetupDetailsPage(meetup, calendar));
    }
}
