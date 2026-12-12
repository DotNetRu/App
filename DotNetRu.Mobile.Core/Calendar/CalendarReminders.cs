#nullable enable
using System.Diagnostics;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Mobile.Core.Calendar;

public enum CalendarResult
{
    Added,
    Removed,
    PermissionDenied,
    NoWritableCalendar,
    InvalidInterval,
    Failure
}

public sealed class CalendarReminders(ICalendarStore store, ICalendarPreferences preferences)
{
    // Hold the lock from the ID lookup through the native write and the preference update.
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<bool> HasReminderAsync(string meetupId)
    {
        await gate.WaitAsync();
        try
        {
            var key = "calendar_" + meetupId;
            var id = preferences.Read(key);
            // Xamarin could save an event ID without ever setting WasCalendarUsed.
            if (string.IsNullOrWhiteSpace(id) || !await store.HasAccessAsync(request: false))
            {
                return false;
            }

            var exists = await Task.Run(() => store.Contains(id));
            if (!exists)
            {
                preferences.Write(key, string.Empty);
            }

            return exists;
        }
        catch (Exception ex)
        {
            // Retain the ID when the provider is unavailable or access has been revoked.
            Debug.WriteLine($"Calendar lookup failed ({ex.GetType().Name}).");
            return false;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<CalendarResult> SetReminderAsync(MeetupModel meetup, bool enabled)
    {
        var reminder = enabled ? CreateReminder(meetup) : null;
        if (enabled && reminder == null)
        {
            return CalendarResult.InvalidInterval;
        }

        await gate.WaitAsync();
        try
        {
            if (!await store.HasAccessAsync(request: true))
            {
                return CalendarResult.PermissionDenied;
            }

            return await Task.Run(() => Update("calendar_" + meetup.Id, reminder));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Calendar update failed ({ex.GetType().Name}).");
            return CalendarResult.Failure;
        }
        finally
        {
            gate.Release();
        }
    }

    private CalendarResult Update(string key, CalendarReminder? reminder)
    {
        var id = preferences.Read(key);
        var exists = !string.IsNullOrWhiteSpace(id) && store.Contains(id);
        if (reminder == null)
        {
            if (exists)
            {
                store.Remove(id);
            }

            preferences.Write(key, string.Empty);
            return CalendarResult.Removed;
        }

        if (!exists)
        {
            var saved = store.Add(preferences.Read("CalendarID"), reminder);
            if (saved == null)
            {
                return CalendarResult.NoWritableCalendar;
            }

            preferences.Write(key, saved.EventId);
            preferences.Write("CalendarID", saved.CalendarId);
        }

        preferences.Write("WasCalendarUsed", true);
        return CalendarResult.Added;
    }

    private static CalendarReminder? CreateReminder(MeetupModel meetup)
    {
        var sessions = meetup.Sessions?.ToArray();
        if (sessions == null || sessions.Length == 0 || sessions[^1].EndTime <= sessions[0].StartTime)
        {
            return null;
        }

        return new CalendarReminder(meetup.Title, meetup.Venue?.Address, sessions[0].StartTime, sessions[^1].EndTime);
    }
}
