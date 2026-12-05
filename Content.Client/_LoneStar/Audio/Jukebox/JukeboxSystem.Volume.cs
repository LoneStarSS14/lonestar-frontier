using Content.Shared.Audio.Jukebox;
using Content.Shared.CCVar;
using Robust.Client.Audio;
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
        SubscribeLocalEvent<AudioComponent, ComponentStartup>(OnAudioStartup);
        SubscribeLocalEvent<AudioComponent, ComponentShutdown>(OnAudioShutdown);
        SubscribeLocalEvent<AudioComponent, AfterAutoHandleStateEvent>(
            OnAudioState, after: [typeof(AudioSystem)]);
        Subs.CVar(_cfg, CCVars.JukeboxVolume, OnJukeboxVolumeChanged, true);
    }

    private void OnAudioStartup(Entity<AudioComponent> audio, ref ComponentStartup args)
    {
        UpdateJukeboxAudioVolume(audio);
    }

    private void OnAudioShutdown(Entity<AudioComponent> audio, ref ComponentShutdown args)
    {
        _jukeboxBaseVolumes.Remove(audio.Owner);
    }

    private void OnAudioState(Entity<AudioComponent> audio, ref AfterAutoHandleStateEvent args)
    {
        UpdateJukeboxAudioVolume(audio);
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
