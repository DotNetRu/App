using System.Globalization;
using Android.Content;
using Android.Provider;
using DotNetRu.Mobile.Core.Calendar;
using Microsoft.Maui.ApplicationModel;
using CalendarColumns = Android.Provider.CalendarContract.ICalendarColumns;
using EventColumns = Android.Provider.CalendarContract.IEventsColumns;
using ReminderColumns = Android.Provider.CalendarContract.IRemindersColumns;

namespace DotNetRu.App.Platforms;

public sealed class NativeCalendarStore : ICalendarStore
{
    private static ContentResolver Resolver =>
        Android.App.Application.Context.ContentResolver ?? throw new InvalidOperationException();

    public async Task<bool> HasAccessAsync(bool request)
    {
        var permission = new CalendarPermission();
        var status = await permission.CheckStatusAsync();
        if (request && status != PermissionStatus.Granted)
        {
            status = await permission.RequestAsync();
        }

        return status == PermissionStatus.Granted;
    }

    public CalendarEventIdentity? Find(string eventId)
    {
        if (!long.TryParse(eventId, CultureInfo.InvariantCulture, out var id))
        {
            return null;
        }

        using var uri = ContentUris.WithAppendedId(CalendarContract.Events.ContentUri!, id);
        using var cursor = Resolver.Query(uri, [EventColumns.Title, EventColumns.Dtstart],
            $"{CalendarContract.ISyncColumns.Deleted} = 0 AND {EventColumns.AllDay} = 0", null, null)
            ?? throw new InvalidOperationException();
        return cursor.MoveToFirst() && cursor.GetString(0) is string title && !cursor.IsNull(1)
            ? new CalendarEventIdentity(title, cursor.GetLong(1))
            : null;
    }

    public SavedReminder? Add(string preferredCalendarId, CalendarReminder reminder)
    {
        var calendarId = GetWritableCalendar(preferredCalendarId);
        if (calendarId == null)
        {
            return null;
        }

        using var entry = new ContentValues();
        entry.Put(EventColumns.CalendarId, calendarId);
        entry.Put(EventColumns.Title, reminder.Title);
        entry.Put(EventColumns.Description, reminder.Title);
        entry.Put(EventColumns.Dtstart, reminder.Start.ToUnixTimeMilliseconds());
        entry.Put(EventColumns.Dtend, reminder.End.ToUnixTimeMilliseconds());
        entry.Put(EventColumns.EventTimezone, TimeZoneInfo.Local.Id);
        if (!string.IsNullOrWhiteSpace(reminder.Location))
        {
            entry.Put(EventColumns.EventLocation, reminder.Location);
        }

        using var alarm = new ContentValues();
        alarm.Put(ReminderColumns.Minutes, CalendarReminder.MinutesBefore);
        alarm.Put(ReminderColumns.Method, (int)RemindersMethod.Alert);

        // Insert both rows together so a failed alarm insert doesn't orphan an event.
        using var addEvent = ContentProviderOperation.NewInsert(CalendarContract.Events.ContentUri!)
            .WithValues(entry).Build();
        using var addAlarm = ContentProviderOperation.NewInsert(CalendarContract.Reminders.ContentUri!)
            .WithValues(alarm).WithValueBackReference(ReminderColumns.EventId, 0).Build();
        var results = Resolver.ApplyBatch(CalendarContract.Authority, [addEvent, addAlarm]);
        var eventId = results?[0].Uri?.LastPathSegment ?? throw new InvalidOperationException();
        return new SavedReminder(calendarId, eventId);
    }

    public void Remove(string eventId, CalendarEventIdentity expected)
    {
        // The provider checks all three values in the delete, even if a sync replaced the row after lookup.
        var selection = $"{IBaseColumns.Id} = ? AND {EventColumns.Title} = ? AND {EventColumns.Dtstart} = ? " +
                        $"AND {EventColumns.AllDay} = 0 AND {CalendarContract.ISyncColumns.Deleted} = 0";
        string[] values = [eventId, expected.Title, expected.StartMilliseconds.ToString(CultureInfo.InvariantCulture)];
        if (Resolver.Delete(CalendarContract.Events.ContentUri!, selection, values) == 0 && Find(eventId) == expected)
        {
            throw new InvalidOperationException();
        }
    }

    private static string? GetWritableCalendar(string preferredCalendarId)
    {
        var filter = $"{CalendarColumns.Visible} = 1 AND {CalendarContract.ISyncColumns.Deleted} = 0 " +
                     $"AND {CalendarColumns.CalendarAccessLevel} >= ?";
        var minimum = ((int)CalendarAccess.AccessContributor).ToString(CultureInfo.InvariantCulture);
        using var cursor = Resolver.Query(CalendarContract.Calendars.ContentUri!, [IBaseColumns.Id], filter,
            [minimum], null) ?? throw new InvalidOperationException();

        string? first = null;
        while (cursor.MoveToNext())
        {
            var id = cursor.GetString(0);
            if (id == preferredCalendarId)
            {
                return id;
            }

            first ??= id;
        }

        return first;
    }

    private sealed class CalendarPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
        [
            (Android.Manifest.Permission.ReadCalendar, true),
            (Android.Manifest.Permission.WriteCalendar, true)
        ];
    }
}
