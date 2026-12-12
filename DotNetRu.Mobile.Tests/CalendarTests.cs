using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Mobile.Core.Calendar;

namespace DotNetRu.Mobile.Tests;

internal static partial class Program
{
    private static async Task CheckCalendarAsync()
    {
        var start = new DateTimeOffset(2026, 5, 27, 19, 0, 0, TimeSpan.FromHours(3));
        var session = new SessionModel { StartTime = start, EndTime = start.AddHours(1) };
        var meetup = new MeetupModel { Id = "test", Title = "DotNetRu", Sessions = [session] };
        var store = new TestCalendar();
        var settings = new TestPreferences();
        var reminders = new CalendarReminders(store, settings);

        Check(!await reminders.HasReminderAsync(meetup.Id) && store.AccessChecks == 0,
            "Browsing the archive without a saved event should never query the calendar.");
        var add = await reminders.SetReminderAsync(meetup, true);
        Check(add == CalendarResult.PermissionDenied && settings.Values.Count == 0,
            "Denying calendar access should leave preferences untouched.");
        store.Authorized = true;
        add = await reminders.SetReminderAsync(meetup, true);
        Check(add == CalendarResult.NoWritableCalendar && settings.Values.Count == 0,
            "A device with no writable calendar should explain the problem and save no IDs.");

        // An existing Xamarin reminder can have no WasCalendarUsed flag.
        settings.Write("calendar_test", "legacy");
        settings.Write("CalendarID", "preferred");
        store.Events.Add("legacy");
        var prompts = store.AccessRequests;
        Check(await reminders.HasReminderAsync(meetup.Id) && prompts == store.AccessRequests,
            "A legacy ID should be recoverable without a permission prompt.");
        store.Authorized = false;
        Check(!await reminders.HasReminderAsync(meetup.Id) && settings.Read("calendar_test") == "legacy",
            "Revoked access should preserve the external ID for later recovery.");
        store.Authorized = true;
        store.Fail = true;
        Check(await reminders.SetReminderAsync(meetup, true) == CalendarResult.Failure &&
              settings.Read("calendar_test") == "legacy" && store.Events.Count == 1,
            "An unavailable provider should neither clear an ID nor create a duplicate.");
        store.Fail = false;
        store.Writable = true;
        add = await reminders.SetReminderAsync(meetup, true);
        Check(add == CalendarResult.Added && store.Created == 0,
            "Repeated add should reuse an existing event.");

        store.Events.Clear();
        Check(!await reminders.HasReminderAsync(meetup.Id) && settings.Read("calendar_test") == "",
            "External deletion should clear the obsolete ID.");
        await Task.WhenAll(reminders.SetReminderAsync(meetup, true), reminders.SetReminderAsync(meetup, true));
        Check(store.Created == 1 && store.PreferredId == "preferred" && settings.Read("CalendarID") == "selected"
              && settings.Values["WasCalendarUsed"] is true && settings.Read("calendar_test") == "new",
            "Concurrent adds should save a single event and preserve the original preference keys.");
        Check(store.Reminder == new CalendarReminder("DotNetRu", null, start, session.EndTime) &&
              CalendarReminder.MinutesBefore == 60, "A reminder should work without a venue and keep the original times.");

        var relaunched = new CalendarReminders(store, settings);
        Check(await relaunched.HasReminderAsync(meetup.Id), "The reminder should survive a relaunch.");
        store.Fail = true;
        Check(await relaunched.SetReminderAsync(meetup, false) == CalendarResult.Failure &&
              settings.Read("calendar_test") == "new", "A failed removal should retain the event ID.");
        store.Fail = false;
        Check(await relaunched.SetReminderAsync(meetup, false) == CalendarResult.Removed &&
              store.Events.Count == 0 && settings.Read("calendar_test") == "" && settings.Read("CalendarID") == "selected",
            "Successful removal should forget only this meetup's event.");

        var checks = store.AccessChecks;
        foreach (var end in new[] { start, start.AddMinutes(-1) })
        {
            session.EndTime = end;
            Check(await reminders.SetReminderAsync(meetup, true) == CalendarResult.InvalidInterval &&
                  session.EndTime == end, "Invalid source times must be preserved and rejected for calendar writes.");
        }

        meetup.Sessions = [];
        Check(await reminders.SetReminderAsync(meetup, true) == CalendarResult.InvalidInterval &&
              store.AccessChecks == checks, "Invalid meetups should never trigger a permission request.");

        var archive = OfflineArchive.Default.Meetups;
        var invalid = archive.Single(m => m.Id == "MskDotNet-23");
        Check(await reminders.SetReminderAsync(invalid, true) == CalendarResult.InvalidInterval &&
              store.AccessChecks == checks, "The inverted MskDotNet-23 interval cannot be saved as an event.");
        var remote = archive.Single(m => m.Id == "SpbDotNet-86");
        Check(await reminders.SetReminderAsync(remote, true) == CalendarResult.Added &&
              store.Reminder == new CalendarReminder(remote.Title, null, remote.Sessions.First().StartTime,
                  remote.Sessions.Last().EndTime), "A meetup without a venue should retain its full schedule.");
    }

    private sealed class TestPreferences : ICalendarPreferences
    {
        public Dictionary<string, object> Values { get; } = new();
        public string Read(string key) => (string)Values.GetValueOrDefault(key, "");
        public void Write(string key, string value) => Values[key] = value;
        public void Write(string key, bool value) => Values[key] = value;
    }

    private sealed class TestCalendar : ICalendarStore
    {
        public bool Authorized { get; set; }
        public bool Writable { get; set; }
        public bool Fail { get; set; }
        public int AccessChecks { get; private set; }
        public int AccessRequests { get; private set; }
        public int Created { get; private set; }
        public HashSet<string> Events { get; } = [];
        public string? PreferredId { get; private set; }
        public CalendarReminder? Reminder { get; private set; }

        public Task<bool> HasAccessAsync(bool request)
        {
            AccessChecks++;
            if (request)
            {
                AccessRequests++;
            }

            return Task.FromResult(Authorized);
        }

        public bool Contains(string eventId) => Fail ? throw new IOException() : Events.Contains(eventId);

        public SavedReminder? Add(string preferredCalendarId, CalendarReminder reminder)
        {
            if (!Writable)
            {
                return null;
            }

            Created++;
            PreferredId = preferredCalendarId;
            Reminder = reminder;
            Events.Add("new");
            return new SavedReminder("selected", "new");
        }

        public void Remove(string eventId) => Events.Remove(eventId);
    }
}
