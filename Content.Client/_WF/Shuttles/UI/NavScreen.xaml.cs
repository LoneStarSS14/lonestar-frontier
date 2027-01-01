using Content.Shared.Shuttles.BUIStates;

namespace Content.Client.Shuttles.UI;

public sealed partial class NavScreen
{
    public event Action<NetEntity?>? OnAutopilotToggled;

    private bool _autopilotEnabled;
    
    //LoneStar start
    private void WfInitialize()
    {
        AutopilotButton.OnPressed += _ => ToggleAutopilot();
    }
    
    private void ToggleAutopilot()
    {
        AutopilotButton.Pressed = _autopilotEnabled;
        // WfUpdateState does not change the button on a failed request (e.g no target or something)
        // In the event that the request fails, this puts the button back to gray
        // WfUpdateState will make the button green on a successful request anyway
        _entManager.TryGetNetEntity(_shuttleEntity, out var shuttle);
        OnAutopilotToggled?.Invoke(shuttle);
    }

    private void WfUpdateState(NavInterfaceState state)
    {
        _autopilotEnabled = state.AutopilotEnabled;
        AutopilotButton.Visible = true;
        AutopilotButton.Pressed = state.AutopilotEnabled;
        AutopilotButton.Disabled = !state.HasAutopilotServer;
    
    }
    //LoneStar end
}
