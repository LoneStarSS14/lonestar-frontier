using Content.Shared.Audio.Jukebox;
using Content.Shared.CCVar;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;

namespace Content.Client.Audio.Jukebox;

public sealed partial class JukeboxSystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;

    private float _jukeboxVolume;
    private readonly Dictionary<EntityUid, float> _jukeboxBaseVolumes = new();

    private void InitializeJukeboxVolume()
    {
        Subs.CVar(_cfg, CCVars.JukeboxVolume, OnJukeboxVolumeChanged, true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<AudioComponent>();
        while (query.MoveNext(out var uid, out var component))
            UpdateJukeboxAudioVolume((uid, component));
    }

    private void OnJukeboxVolumeChanged(float volume)
    {
        _jukeboxVolume = SharedAudioSystem.GainToVolume(volume);

        var query = EntityQueryEnumerator<AudioComponent>();
        while (query.MoveNext(out var uid, out var component))
            UpdateJukeboxAudioVolume((uid, component));
    }

    private void UpdateJukeboxAudioVolume(Entity<AudioComponent> audio)
    {
        if (!TryComp(audio.Owner, out TransformComponent? xform) ||
            !HasComp<JukeboxComponent>(xform.ParentUid))
        {
            return;
        }

        if (!_jukeboxBaseVolumes.TryGetValue(audio.Owner, out var baseVolume))
        {
            baseVolume = audio.Comp.Params.Volume;
            _jukeboxBaseVolumes[audio.Owner] = baseVolume;
        }

        Audio.SetVolume(audio.Owner, baseVolume + _jukeboxVolume, audio.Comp);
    }
}
