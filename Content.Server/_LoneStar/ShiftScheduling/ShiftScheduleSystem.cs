using System.Globalization;
using System.IO;
using System.Text.Json;
using Content.Server._NF.RoundNotifications.Events;
using Content.Server.GameTicking;
using Content.Shared._LoneStar.ShiftScheduling;
using Content.Shared.GameTicking;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._LoneStar.ShiftScheduling;

public sealed class ShiftScheduleSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _config = default!;
    [Dependency] private readonly IResourceManager _resources = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly GameTicker _ticker = default!;

    private static readonly ResPath SchedulePath = new("/shift-schedule.json");
    private string _schedule = string.Empty;
    private TimeSpan? _scheduledEnd;

    public string Schedule => _schedule;
    public float BufferHours => _config.GetCVar(ShiftScheduleCVars.BufferHours);
    public bool AutoCallEnabled => _ticker.ShiftEndAutoCallEnabled;
    public bool IsScheduledShiftEnd => _scheduledEnd.HasValue && _ticker.ShiftEndTime == _scheduledEnd;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundStartedEvent>(OnRoundStarted);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundCleanup);
        LoadSchedule();
    }

    private void LoadSchedule()
    {
        if (!_resources.UserData.Exists(SchedulePath))
            return;

        try
        {
            using var stream = _resources.UserData.OpenRead(SchedulePath);
            var saved = JsonSerializer.Deserialize<ScheduleData>(stream);
            if (saved == null || !WeeklyShiftSchedule.TryParse(saved.Schedule, out _) || !ValidBuffer(saved.BufferHours))
            {
                Log.Error("Invalid saved shift schedule; automatic scheduling is disabled.");
                return;
            }

            _schedule = saved.Schedule;
            _config.SetCVar(ShiftScheduleCVars.BufferHours, saved.BufferHours);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Log.Error($"Could not load shift schedule: {e}");
        }
    }

    public string Save(string schedule, string bufferText)
    {
        if (!WeeklyShiftSchedule.TryParse(schedule, out _))
            return "invalid-schedule";

        if (!float.TryParse(bufferText, NumberStyles.Float, CultureInfo.InvariantCulture, out var buffer) ||
            !ValidBuffer(buffer))
            return "invalid-buffer";

        var root = _resources.UserData.RootDir;
        if (root == null)
        {
            Log.Error("Cannot persist shift schedule: user data has no filesystem path.");
            return "save-failed";
        }

        var path = Path.Combine(root, "shift-schedule.json");
        var temporary = Path.Combine(root, $"shift-schedule-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new ScheduleData(schedule, buffer)));
            File.Move(temporary, path, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Could not save shift schedule: {e}");
            return "save-failed";
        }
        finally
        {
            try
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Log.Error($"Could not remove temporary shift schedule file: {e}");
            }
        }

        _schedule = schedule;
        _config.SetCVar(ShiftScheduleCVars.BufferHours, buffer);
        return "saved";
    }

    private void OnRoundStarted(RoundStartedEvent ev)
    {
        var buffer = BufferHours;
        if (!ValidBuffer(buffer))
        {
            Log.Error("Invalid shift schedule buffer CVar; automatic scheduling is disabled for this shift.");
            return;
        }

        if (!WeeklyShiftSchedule.TryParse(_schedule, out var markers) || markers.Count == 0)
            return;

        var now = DateTime.UtcNow;
        var next = WeeklyShiftSchedule.FindNext(markers, now, buffer);
        _scheduledEnd = _timing.RealTime + (next!.Value - now);
        _ticker.ShiftEndTime = _scheduledEnd;
        Log.Info($"Shift scheduled to end at {next:yyyy-MM-dd HH:mm} UTC.");
    }

    private void OnRoundCleanup(RoundRestartCleanupEvent ev)
    {
        if (IsScheduledShiftEnd)
            _ticker.ShiftEndTime = null;
        _scheduledEnd = null;
    }

    private static bool ValidBuffer(float hours) =>
        float.IsFinite(hours) && hours >= 0 && hours < (DateTime.MaxValue - DateTime.UtcNow).TotalHours - 168;

    private sealed record ScheduleData(string Schedule, float BufferHours);
}
