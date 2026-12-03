using Robust.Shared.Configuration;

namespace Content.Shared.Floofstation;

/// <summary>
/// Floofstation specific cvars.
/// </summary>
[CVarDefs]
// ReSharper disable once InconsistentNaming - Shush you
public sealed class FloofCCVars
{
    public static readonly CVarDef<bool> HoldLookUp =
        CVarDef.Create("rest.hold_look_up", false, CVar.CLIENT | CVar.ARCHIVE);
}
