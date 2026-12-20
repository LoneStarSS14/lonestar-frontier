using System.Globalization;
using Content.Client.Administration.UI;
using Content.Client.Eui;
using Content.Shared._LoneStar.ShiftScheduling;
using Content.Shared.Eui;

namespace Content.Client._LoneStar.ShiftScheduling;

public sealed class ShiftScheduleEui : BaseEui
{
    private readonly ShiftSettingsWindow _window = new();

    public ShiftScheduleEui()
    {
        _window.OnClose += () => SendMessage(new CloseEuiMessage());
        _window.SaveScheduleButton.OnPressed += _ =>
            SendMessage(new SaveShiftScheduleMessage(_window.ScheduleInput.Text, _window.ScheduleBufferInput.Text));
    }

    public override void Opened() => _window.OpenCentered();
    public override void Closed() => _window.Close();

    public override void HandleState(EuiStateBase state)
    {
        if (state is not ShiftScheduleState schedule)
            return;
        _window.ScheduleInput.Text = schedule.Schedule;
        _window.ScheduleBufferInput.Text = schedule.BufferHours.ToString(CultureInfo.InvariantCulture);
        _window.SetAutoCallState(schedule.AutoCallEnabled);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        if (msg is ShiftScheduleResultMessage result)
            _window.ScheduleStatus.Text = Loc.GetString($"shift-schedule-{result.Status}");
    }
}
