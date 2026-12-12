using System;
using System.Linq;
using System.Threading.Tasks;
using DotNetRu.Clients.Portable.Model.Extensions;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.Clients.UI.News;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Mobile.Core.Calendar;

namespace DotNetRu.Clients.UI.Meetups;

public sealed class MeetupDetailsViewModel(MeetupModel meetup, CalendarService calendar) : ViewModelBase
{
    private bool isReminderSet;
    private int lookupVersion;

    public MeetupModel MeetupModel => meetup;
    public string MeetupDate => meetup.StartTime?.ToString("D", AppResources.Culture);
    public string MeetupTime => meetup.GetDisplayTime();
    public bool HasVenue => meetup.Venue != null;
    public bool HasFriends => meetup.Friends.Any();

    public bool IsReminderSet
    {
        get => isReminderSet;
        private set => SetProperty(ref isReminderSet, value);
    }

    public async Task RefreshReminderAsync()
    {
        if (!IsBusy)
        {
            var version = ++lookupVersion;
            var found = await calendar.HasReminderAsync(meetup.Id);
            if (version == lookupVersion)
            {
                IsReminderSet = found;
            }
        }
    }

    public async Task<string> ToggleReminderAsync()
    {
        if (IsBusy)
        {
            return null;
        }

        try
        {
            IsBusy = true;
            lookupVersion++;
            var result = await calendar.SetReminderAsync(meetup, !IsReminderSet);
            if (result is CalendarResult.Added or CalendarResult.Removed)
            {
                IsReminderSet = result == CalendarResult.Added;
            }

            return CalendarService.Message(result);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task OpenVenueAsync() => Uri.TryCreate(meetup.Venue?.MapUrl, UriKind.Absolute, out var url)
        ? ExecuteLaunchBrowserAsync(url)
        : Task.CompletedTask;
}
