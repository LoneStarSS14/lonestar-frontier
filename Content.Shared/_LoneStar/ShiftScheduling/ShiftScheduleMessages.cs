using Content.Shared.Eui;
using Robust.Shared.Configuration;
using Robust.Shared.Serialization;

namespace Content.Shared._LoneStar.ShiftScheduling;

[CVarDefs]
public sealed class ShiftScheduleCVars
{
    /// <summary>
    /// Minimum scheduled shift length in hours. The admin panel persists its value with the schedule.
    /// </summary>
    public static readonly CVarDef<float> BufferHours =
        CVarDef.Create("lonestar.shift_schedule_buffer_hours", 2f, CVar.SERVERONLY);
}

[Serializable, NetSerializable]
public sealed class ShiftScheduleState(string schedule, float bufferHours, bool autoCallEnabled) : EuiStateBase
{
    public string Schedule = schedule;
    public float BufferHours = bufferHours;
    public bool AutoCallEnabled = autoCallEnabled;
}

[Serializable, NetSerializable]
public sealed class ShiftScheduleResultMessage(string status) : EuiMessageBase
{
    public string Status = status;
}

[Serializable, NetSerializable]
public sealed class SaveShiftScheduleMessage(string schedule, string bufferHours) : EuiMessageBase
{
    public string Schedule = schedule;
    public string BufferHours = bufferHours;
}
