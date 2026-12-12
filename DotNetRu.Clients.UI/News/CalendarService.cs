using System.Threading.Tasks;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Mobile.Core.Calendar;
using Microsoft.Maui.Storage;

namespace DotNetRu.Clients.UI.News;

public sealed class CalendarService(ICalendarStore store)
{
    private readonly CalendarReminders reminders = new(store, new CalendarPreferences());

    public Task<bool> HasReminderAsync(MeetupModel meetup) => reminders.HasReminderAsync(meetup);

    public Task<CalendarResult> SetReminderAsync(MeetupModel meetup, bool enabled) =>
        reminders.SetReminderAsync(meetup, enabled);

    public static string Message(CalendarResult result) => result switch
    {
        CalendarResult.Added => AppResources.AddedToCalendar,
        CalendarResult.Removed => AppResources.RemovedFromCalendar,
        CalendarResult.PermissionDenied => AppResources.CalendarPermissionDenied,
        CalendarResult.NoWritableCalendar => AppResources.NoWritableCalendar,
        CalendarResult.InvalidInterval => AppResources.CalendarInvalidInterval,
        _ => AppResources.CalendarUpdateFailed
    };

    private sealed class CalendarPreferences : ICalendarPreferences
    {
        public string Read(string key) => Preferences.Default.Get(key, string.Empty);
        public void Write(string key, string value) => Preferences.Default.Set(key, value);
        public void Write(string key, bool value) => Preferences.Default.Set(key, value);
    }
}
