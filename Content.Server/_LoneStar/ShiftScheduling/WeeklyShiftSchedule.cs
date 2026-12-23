using System.Globalization;

namespace Content.Server._LoneStar.ShiftScheduling;

internal static class WeeklyShiftSchedule
{
    private const int MaxScheduleLength = 4096;

    public static bool TryParse(string? schedule, out List<(DayOfWeek Day, TimeSpan Time)> markers)
    {
        markers = new();
        if (schedule == null || schedule.Length > MaxScheduleLength)
            return false;
        if (string.IsNullOrWhiteSpace(schedule))
            return true;

        foreach (var entry in schedule.Split(','))
        {
            var parts = entry.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 ||
                !Enum.TryParse<DayOfWeek>(parts[0], true, out var day) ||
                !Enum.IsDefined(day) ||
                !string.Equals(parts[0], day.ToString(), StringComparison.OrdinalIgnoreCase) ||
                !TimeSpan.TryParseExact(parts[1], @"hh\:mm", CultureInfo.InvariantCulture, out var time) ||
                time >= TimeSpan.FromDays(1))
                return false;
            markers.Add((day, time));
        }
        return true;
    }

    public static DateTime? FindNext(List<(DayOfWeek Day, TimeSpan Time)> markers, DateTime now, float bufferHours)
    {
        var earliest = now.AddHours(bufferHours);
        DateTime? next = null;
        foreach (var marker in markers)
        {
            var days = ((int) marker.Day - (int) earliest.DayOfWeek + 7) % 7;
            var candidate = earliest.Date.AddDays(days).Add(marker.Time);
            if (candidate < earliest || candidate <= now)
                candidate = candidate.AddDays(7);
            if (next == null || candidate < next)
                next = candidate;
        }
        return next;
    }
}
