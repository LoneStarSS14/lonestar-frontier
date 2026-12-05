using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    ///     Jukebox music and sound effects volume.
    /// </summary>
    public static readonly CVarDef<float> JukeboxVolume =
        CVarDef.Create("audio.jukebox_volume", 1f, CVar.ARCHIVE | CVar.CLIENTONLY);
}
