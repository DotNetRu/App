#nullable enable

namespace DotNetRu.Mobile.Core.Calendar;

public sealed record CalendarReminder(string Title, string? Location, DateTimeOffset Start, DateTimeOffset End)
{
    public const int MinutesBefore = 60;
}

public sealed record SavedReminder(string CalendarId, string EventId);

public interface ICalendarStore
{
    Task<bool> HasAccessAsync(bool request);

    bool Contains(string eventId);

    // A null return means the device has no writable calendar.
    SavedReminder? Add(string preferredCalendarId, CalendarReminder reminder);

    void Remove(string eventId);
}

public interface ICalendarPreferences
{
    string Read(string key);
    void Write(string key, string value);
    void Write(string key, bool value);
}
