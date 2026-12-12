#nullable enable

namespace DotNetRu.Mobile.Core.Calendar;

public sealed record CalendarReminder(string Title, string? Location, DateTimeOffset Start, DateTimeOffset End)
{
    public const int MinutesBefore = 60;

    public CalendarEventIdentity Identity => new(Title, Start.ToUnixTimeMilliseconds());
}

// A restored native ID alone can point to an unrelated event on this device.
public sealed record CalendarEventIdentity(string Title, long StartMilliseconds);

public sealed record SavedReminder(string CalendarId, string EventId);

public interface ICalendarStore
{
    Task<bool> HasAccessAsync(bool request);

    CalendarEventIdentity? Find(string eventId);

    // A null return means the device has no writable calendar.
    SavedReminder? Add(string preferredCalendarId, CalendarReminder reminder);

    // Recheck identity at deletion in case the entry changed since Find.
    void Remove(string eventId, CalendarEventIdentity expected);
}

public interface ICalendarPreferences
{
    string Read(string key);
    void Write(string key, string value);
    void Write(string key, bool value);
}
