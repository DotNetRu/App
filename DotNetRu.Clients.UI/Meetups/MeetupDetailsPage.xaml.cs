using System;
using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.Clients.UI.Meetups;
using DotNetRu.Clients.UI.News;
using DotNetRu.Clients.UI.Pages.Friends;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Pages.Sessions;

public partial class MeetupDetailsPage : BasePage
{
    private readonly MeetupDetailsViewModel viewModel;

    public MeetupDetailsPage(MeetupModel meetup, CalendarService calendar)
    {
        InitializeComponent();
        BindingContext = viewModel = new MeetupDetailsViewModel(meetup, calendar);
    }

    public override AppPage PageType => AppPage.Meetup;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.RefreshReminderAsync();
    }

    private async void OnSessionTapped(object sender, TappedEventArgs args)
    {
        if (args.Parameter is SessionModel session)
        {
            await NavigationService.PushAsync(Navigation, new TalkPage(session.Talk));
        }
    }

    private async void OnFriendTapped(object sender, TappedEventArgs args)
    {
        if (args.Parameter is FriendModel friend)
        {
            await NavigationService.PushAsync(Navigation, new FriendDetailsPage(friend));
        }
    }

    private async void OnVenueTapped(object sender, TappedEventArgs args) => await viewModel.OpenVenueAsync();

    private async void OnCalendarClicked(object sender, EventArgs args)
    {
        var message = await viewModel.ToggleReminderAsync();
        if (message != null && Window != null)
        {
            await DisplayAlertAsync(AppResources.Calendar, message, "OK");
        }
    }
}
