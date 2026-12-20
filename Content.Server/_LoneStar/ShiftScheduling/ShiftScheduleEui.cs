using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.EUI;
using Content.Shared._LoneStar.ShiftScheduling;
using Content.Shared.Administration;
using Content.Shared.Database;
using Content.Shared.Eui;
using Robust.Shared.Console;

namespace Content.Server._LoneStar.ShiftScheduling;

[AdminCommand(AdminFlags.Round)]
public sealed class OpenShiftSettingsCommand : IConsoleCommand
{
    [Dependency] private readonly EuiManager _eui = default!;
    public string Command => "shiftsettings";
    public string Description => Loc.GetString("shift-schedule-command-description");
    public string Help => Loc.GetString("shift-schedule-command-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is not { } player)
        {
            shell.WriteError(Loc.GetString("shell-cannot-run-command-from-server"));
            return;
        }

        _eui.OpenEui(new ShiftScheduleEui(), player);
    }
}

public sealed class ShiftScheduleEui : BaseEui
{
    [Dependency] private readonly IAdminManager _admins = default!;
    [Dependency] private readonly IAdminLogManager _logs = default!;
    private readonly ShiftScheduleSystem _scheduler;

    public ShiftScheduleEui()
    {
        IoCManager.InjectDependencies(this);
        _scheduler = IoCManager.Resolve<IEntitySystemManager>().GetEntitySystem<ShiftScheduleSystem>();
    }

    public override void Opened() => StateDirty();

    public override EuiStateBase GetNewState() =>
        new ShiftScheduleState(_scheduler.Schedule, _scheduler.BufferHours, _scheduler.AutoCallEnabled);

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (msg is not SaveShiftScheduleMessage save)
            return;

        if (!_admins.HasAdminFlag(Player, AdminFlags.Round))
        {
            Close();
            return;
        }

        var result = _scheduler.Save(save.Schedule, save.BufferHours);
        if (result == "saved")
            _logs.Add(LogType.AdminCommands, LogImpact.High,
                $"{Player.Name} ({Player.UserId}) changed the weekly shift schedule to '{save.Schedule}' and buffer to {save.BufferHours} hours.");
        SendMessage(new ShiftScheduleResultMessage(result));
    }
}
