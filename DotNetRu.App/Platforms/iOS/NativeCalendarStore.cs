using DotNetRu.Mobile.Core.Calendar;
using EventKit;
using Foundation;

namespace DotNetRu.App.Platforms;

public sealed class NativeCalendarStore : ICalendarStore, IDisposable
{
    private const string CalendarName = "DotNetRu";
    private readonly EKEventStore store = new();

    public async Task<bool> HasAccessAsync(bool request)
    {
        var status = EKEventStore.GetAuthorizationStatus(EKEntityType.Event);
        if (!request || status == EKAuthorizationStatus.Authorized)
        {
            return status == EKAuthorizationStatus.Authorized;
        }

        if (status is EKAuthorizationStatus.Denied or EKAuthorizationStatus.Restricted)
        {
            return false;
        }

        // Looking up and removing an existing reminder requires full calendar access.
        if (OperatingSystem.IsIOSVersionAtLeast(17))
        {
            await store.RequestFullAccessToEventsAsync();
        }
        else
        {
            await store.RequestAccessAsync(EKEntityType.Event);
        }

        return EKEventStore.GetAuthorizationStatus(EKEntityType.Event) == EKAuthorizationStatus.Authorized;
    }

    public CalendarEventIdentity? Find(string eventId)
    {
        // Discard cached objects to see edits and deletions made in Calendar.
        store.Reset();
        using var entry = store.EventFromIdentifier(eventId);
        return IdentityOf(entry);
    }

    public SavedReminder? Add(string preferredCalendarId, CalendarReminder reminder)
    {
        store.Reset();
        var calendar = GetWritableCalendar(preferredCalendarId);
        if (calendar == null)
        {
            return null;
        }

        using var entry = EKEvent.FromStore(store);
        entry.Calendar = calendar;
        entry.Title = reminder.Title;
        entry.Notes = reminder.Title;
        entry.Location = reminder.Location;
        entry.StartDate = NSDate.FromTimeIntervalSince1970(reminder.Start.ToUnixTimeMilliseconds() / 1000d);
        entry.EndDate = NSDate.FromTimeIntervalSince1970(reminder.End.ToUnixTimeMilliseconds() / 1000d);
        using var alarm = EKAlarm.FromTimeInterval(-TimeSpan.FromMinutes(CalendarReminder.MinutesBefore).TotalSeconds);
        entry.AddAlarm(alarm);
        if (!store.SaveEvent(entry, EKSpan.ThisEvent, true, out _) || string.IsNullOrEmpty(entry.EventIdentifier))
        {
            throw new InvalidOperationException();
        }

        return new SavedReminder(calendar.CalendarIdentifier, entry.EventIdentifier);
    }

    public void Remove(string eventId, CalendarEventIdentity expected)
    {
        store.Reset();
        using var entry = store.EventFromIdentifier(eventId);
        if (entry != null && IdentityOf(entry) == expected && !store.RemoveEvent(entry, EKSpan.ThisEvent, true, out _))
        {
            throw new InvalidOperationException();
        }
    }

    private static CalendarEventIdentity? IdentityOf(EKEvent? entry)
    {
        if (entry == null || entry.AllDay || entry.Title == null || entry.StartDate == null)
        {
            return null;
        }

        return new CalendarEventIdentity(entry.Title, (long)Math.Round(entry.StartDate.SecondsSince1970 * 1000));
    }

    private EKCalendar? GetWritableCalendar(string preferredCalendarId)
    {
        var calendars = store.GetCalendars(EKEntityType.Event).Where(c => c.AllowsContentModifications).ToList();
        var existing = calendars.FirstOrDefault(c => c.CalendarIdentifier == preferredCalendarId)
            ?? calendars.FirstOrDefault(c => c.Title == CalendarName);
        if (existing != null)
        {
            return existing;
        }

        var primary = store.DefaultCalendarForNewEvents;
        if (primary?.AllowsContentModifications != true)
        {
            return null;
        }

        // Retain Xamarin's dedicated calendar when the default account allows creating one.
        var calendar = EKCalendar.Create(EKEntityType.Event, store);
        calendar.Title = CalendarName;
        calendar.Source = primary.Source;
        return store.SaveCalendar(calendar, true, out _) ? calendar : primary;
    }

    public void Dispose() => store.Dispose();
}
