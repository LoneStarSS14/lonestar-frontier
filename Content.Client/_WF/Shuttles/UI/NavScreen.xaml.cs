using Content.Shared.Shuttles.BUIStates;

namespace Content.Client.Shuttles.UI;

public sealed partial class NavScreen
{
    public event Action<NetEntity?>? OnAutopilotToggled;

    private bool _autopilotEnabled;

    private void WfInitialize()
    {
        AutopilotButton.OnPressed += _ => ToggleAutopilot();
    }
    
    private void ToggleAutopilot()
    {
    AutopilotButton.Pressed = _autopilotEnabled; // wait for server

    _entManager.TryGetNetEntity(_shuttleEntity, out var shuttle);
    OnAutopilotToggled?.Invoke(shuttle);
    }

    private void WfUpdateState(NavInterfaceState state)
    {
        Logger.GetSawmill("autopilot").Info($"Client got server={state.HasAutopilotServer}");
        _autopilotEnabled = state.AutopilotEnabled;
        AutopilotButton.Visible = true;
        AutopilotButton.Pressed = state.AutopilotEnabled;
        AutopilotButton.Disabled = !state.HasAutopilotServer;
    
    }
}
