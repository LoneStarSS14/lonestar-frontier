using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared.Audio.Jukebox;
using Content.Shared.Power;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
// using Robust.Shared.Player; // LoneStar
using Robust.Shared.Prototypes;
using JukeboxComponent = Content.Shared.Audio.Jukebox.JukeboxComponent;
using Robust.Shared.Random; // wizden#42210
using Robust.Shared.Containers; // Frontier

namespace Content.Server.Audio.Jukebox;


public sealed partial class JukeboxSystem : SharedJukeboxSystem
{
    // LoneStar start; Jukebox UX
    private static readonly ResolvedPathSpecifier StartingSong =
        new("/Audio/_LoneStar/Structures/Jukebox/starting_song.ogg");
    private static readonly SoundCollectionSpecifier RecordScratch =
        new("LSJukeboxRecordScratch");
    private const float TrackStartDelay = 0.5f;
    // LoneStar end

    [Dependency] private IPrototypeManager _protoManager = default!;
    [Dependency] private AppearanceSystem _appearanceSystem = default!;
    [Dependency] private IRobustRandom _random = default!; // wizden#42210
    [Dependency] private TransformSystem _transform = default!; // Frontier
    [Dependency] private UserInterfaceSystem _userInterface = default!; // LoneStar

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<JukeboxComponent, JukeboxSelectedMessage>(OnJukeboxSelected);
        SubscribeLocalEvent<JukeboxComponent, JukeboxPlayingMessage>(OnJukeboxPlay);
        SubscribeLocalEvent<JukeboxComponent, JukeboxPauseMessage>(OnJukeboxPause);
        SubscribeLocalEvent<JukeboxComponent, JukeboxStopMessage>(OnJukeboxStop);
        SubscribeLocalEvent<JukeboxComponent, JukeboxSetPlaybackModeMessage>(OnJukeboxSetPlayback); // Frontier
        // SubscribeLocalEvent<JukeboxComponent, JukeboxSetTimeMessage>(OnJukeboxSetTime); // LoneStar
        SubscribeLocalEvent<JukeboxComponent, ComponentInit>(OnComponentInit);
        SubscribeLocalEvent<JukeboxComponent, ComponentShutdown>(OnComponentShutdown);
        SubscribeLocalEvent<JukeboxComponent, EntRemovedFromContainerMessage>(OnRecordRemoved); // Frontier

        SubscribeLocalEvent<JukeboxComponent, ComponentStartup>(OnComponentStartup); // Frontier
        SubscribeLocalEvent<JukeboxComponent, PowerChangedEvent>(OnPowerChanged);
    }

    private void OnComponentInit(EntityUid uid, JukeboxComponent component, ComponentInit args)
    {
        if (HasComp<ApcPowerReceiverComponent>(uid))
        {
            TryUpdateVisualState(uid, component);
        }
    }

    private void OnJukeboxPlay(EntityUid uid, JukeboxComponent component, ref JukeboxPlayingMessage args)
    {
        if (Exists(component.AudioStream))
        {
            PlayRecordScratch((uid, component));
            Audio.SetState(component.AudioStream, AudioState.Playing);
        }
        else
        {
            component.AudioStream = Audio.Stop(component.AudioStream);

            // Frontier: Shuffling feature.
            if (component.PlaybackMode == JukeboxPlaybackMode.Shuffle && !component.FirstPlay)
            {
                if (!TryComp<ContainerManagerComponent>(uid, out var containers))
                    return;

                // Build a list of music available in the jukebox
                HashSet<ProtoId<JukeboxPrototype>> availableMusic = new();

                foreach (var container in containers.Containers.Values)
                {
                    foreach (var ent in container.ContainedEntities)
                    {
                        if (!TryComp(ent, out JukeboxContainerComponent? tracklist))
                            continue;

                        foreach (var trackID in tracklist.Tracks)
                        {
                            availableMusic.Add(trackID);
                        }
                    }
                }

                // prevent repeats
                availableMusic.Remove(component.SelectedSongId!.Value);

                if (availableMusic.Count == 0)
                {
                    component.SelectedSongId = null;
                    component.FirstPlay = true;
                    Dirty(uid, component);
                    return;
                }
                else
                {
                    component.SelectedSongId = _random.Pick(availableMusic);
                }
                // End Frontier
            }

            if (string.IsNullOrEmpty(component.SelectedSongId) ||
                !_protoManager.TryIndex(component.SelectedSongId, out var jukeboxProto))
            {
                return;
            }

            // component.AudioStream = Audio.PlayPvs(jukeboxProto.Path, uid, AudioParams.Default.WithMaxDistance(10f))?.Entity; // LoneStar

            // LoneStar start: Jukebox UX

            if (!TryGetRecordForSong(uid, component.SelectedSongId.Value, component.PlayingRecord, out var record))
                return;

            if (component.PlayingRecord != record)
            {
                component.PlayingRecord = record;
                component.PendingTrackStart = true;
                component.TrackStartTimeRemaining =
                    (float)Audio.GetAudioLength(StartingSong).TotalSeconds + TrackStartDelay;
                component.AudioStream = Audio.PlayPvs(StartingSong, uid,
                    AudioParams.Default.WithMaxDistance(10f))?.Entity;
                SetAudioOffset(component);
            }
            else
            {
                PlaySelectedTrack(uid, component, jukeboxProto);
            }

            component.FirstPlay = false;
            // LoneStar end

            Dirty(uid, component);
        }
    }

    private void OnJukeboxPause(Entity<JukeboxComponent> ent, ref JukeboxPauseMessage args)
    {
        if (Audio.IsPlaying(ent.Comp.AudioStream))
            PlayRecordScratch(ent);

        Audio.SetState(ent.Comp.AudioStream, AudioState.Paused);
    }

    // private void OnJukeboxSetTime(EntityUid uid, JukeboxComponent component, JukeboxSetTimeMessage args) // LoneStar
    // {
    //     if (TryComp(args.Actor, out ActorComponent? actorComp))
    //     {
    //         var offset = actorComp.PlayerSession.Channel.Ping * 1.5f / 1000f;
    //         Audio.SetPlaybackPosition(component.AudioStream, args.SongTime + offset);
    //     }
    // }

    private void OnPowerChanged(Entity<JukeboxComponent> entity, ref PowerChangedEvent args)
    {
        TryUpdateVisualState(entity);

        if (!this.IsPowered(entity.Owner, EntityManager))
        {
            Stop(entity);
        }
    }

    private void OnJukeboxStop(Entity<JukeboxComponent> entity, ref JukeboxStopMessage args)
    {
        Stop(entity);
    }

    // LoneStar start; Jukebox UX
    private void Stop(Entity<JukeboxComponent> entity, bool recordRemoved = false)
    {
        if (Audio.IsPlaying(entity.Comp.AudioStream))
            PlayRecordScratch(entity);

        //Audio.SetState(entity.Comp.AudioStream, AudioState.Stopped); // No longer needed since we're removing the AudioStream.
        entity.Comp.AudioStream = Audio.Stop(entity.Comp.AudioStream);
        entity.Comp.FirstPlay = true;
        entity.Comp.PendingTrackStart = false;
        entity.Comp.TrackStartTimeRemaining = 0f;
        if (recordRemoved)
            entity.Comp.PlayingRecord = null;

        Dirty(entity);
    }
    // LoneStar end

    private void OnJukeboxSelected(EntityUid uid, JukeboxComponent component, JukeboxSelectedMessage args)
    {
        // LoneStar start; Jukebox UX
        if (component.PendingTrackStart)
            return;

        bool wasPlaying = Audio.IsPlaying(component.AudioStream);
        if (wasPlaying)
            PlayRecordScratch((uid, component));

        component.SelectedSongId = args.SongId;
        DirectSetVisualState(uid, JukeboxVisualState.Select);
        component.Selecting = true;
        component.SelectAccumulator = 0;
        component.AudioStream = Audio.Stop(component.AudioStream);
        component.PendingTrackStart = false;
        component.TrackStartTimeRemaining = 0f;
        component.FirstPlay = true; // Prevent shuffling
        if (wasPlaying)
        {
            var msg = new JukeboxPlayingMessage();
            OnJukeboxPlay(uid, component, ref msg);
        }
        // LoneStar end

        Dirty(uid, component);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<JukeboxComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Selecting)
            {
                comp.SelectAccumulator += frameTime;
                if (comp.SelectAccumulator >= 0.5f)
                {
                    comp.SelectAccumulator = 0f;
                    comp.Selecting = false;

                    TryUpdateVisualState(uid, comp);
                }
            }
            // LoneStar start; Jukebox UX
            if (comp.PendingTrackStart)
            {
                if (GetAudioState(comp.AudioStream) != AudioState.Paused)
                {
                    comp.TrackStartTimeRemaining -= frameTime;
                    if (comp.TrackStartTimeRemaining <= 0f)
                    {
                        comp.PendingTrackStart = false;
                        comp.TrackStartTimeRemaining = 0f;
                        comp.AudioStream = Audio.Stop(comp.AudioStream);

                        if (_protoManager.TryIndex(comp.SelectedSongId, out var jukeboxProto))
                            PlaySelectedTrack(uid, comp, jukeboxProto);

                        Dirty(uid, comp);
                    }
                }

                continue;
            }
            // LoneStar end

            // Frontier: Replay feature. Please pitch in if you have better ideas. This is a pretty bad implementation.
            if (comp.PlaybackMode != JukeboxPlaybackMode.Single && comp.AudioStream != null &&
                GetAudioState(comp.AudioStream) == AudioState.Stopped)
            {
                var msg = new JukeboxPlayingMessage();
                OnJukeboxPlay(uid, comp, ref msg);
            }
            // End Frontier
        }
    }

    private void OnComponentShutdown(EntityUid uid, JukeboxComponent component, ComponentShutdown args)
    {
        component.AudioStream = Audio.Stop(component.AudioStream);
    }

    private void DirectSetVisualState(EntityUid uid, JukeboxVisualState state)
    {
        _appearanceSystem.SetData(uid, JukeboxVisuals.VisualState, state);
    }

    private void TryUpdateVisualState(EntityUid uid, JukeboxComponent? jukeboxComponent = null)
    {
        if (!Resolve(uid, ref jukeboxComponent))
            return;

        var finalState = JukeboxVisualState.On;

        if (!this.IsPowered(uid, EntityManager))
        {
            finalState = JukeboxVisualState.Off;
        }

        _appearanceSystem.SetData(uid, JukeboxVisuals.VisualState, finalState);
    }

    // LoneStar start; Jukebox UX
    private void OnComponentStartup(Entity<JukeboxComponent> entity, ref ComponentStartup ev)
    {
        UpdateUI(entity);
    }

    private void UpdateUI(Entity<JukeboxComponent> ent)
    {
        var state = new JukeboxInterfaceState(ent.Comp.PlaybackMode);
        _userInterface.SetUiState(ent.Owner, JukeboxUiKey.Key, state);
    }

    private void OnJukeboxSetPlayback(Entity<JukeboxComponent> ent,
        ref JukeboxSetPlaybackModeMessage playbackModeMessage)
    {
        if (ent.Comp.PlaybackMode != playbackModeMessage.PlaybackMode)
        {
            ent.Comp.PlaybackMode = playbackModeMessage.PlaybackMode;
            UpdateUI(ent);
            Dirty(ent);
        }
    }

    public AudioState GetAudioState(EntityUid? entity, AudioComponent? component = null)
    {
        if (entity == null || !Resolve(entity.Value, ref component, false))
            return AudioState.Stopped;

        return component.State;
    }

    // Frontier
    private void OnRecordRemoved(Entity<JukeboxComponent> entity, ref EntRemovedFromContainerMessage args)
    {
        if (args.Entity != entity.Comp.PlayingRecord)
            return;

        Stop(entity, true);
    }
    // End Frontier

    private bool TryGetRecordForSong(EntityUid jukebox, ProtoId<JukeboxPrototype> song,
        EntityUid? preferredRecord, out EntityUid record)
    {
        record = EntityUid.Invalid;

        if (TryComp<ContainerManagerComponent>(jukebox, out var containers))
        {
            foreach (var container in containers.Containers.Values)
            {
                foreach (var entity in container.ContainedEntities)
                {
                    if (!TryComp(entity, out JukeboxContainerComponent? tracklist) ||
                        !tracklist.Tracks.Contains(song))
                    {
                        continue;
                    }

                    if (entity == preferredRecord)
                    {
                        record = entity;
                        return true;
                    }

                    if (record == EntityUid.Invalid)
                        record = entity;
                }
            }
        }

        return record != EntityUid.Invalid;
    }

    private void PlaySelectedTrack(EntityUid jukebox, JukeboxComponent component,
        JukeboxPrototype jukeboxProto)
    {
        component.AudioStream = Audio.PlayPvs(jukeboxProto.Path, jukebox,
            AudioParams.Default.WithMaxDistance(10f))?.Entity;

        SetAudioOffset(component);
    }

    private void SetAudioOffset(JukeboxComponent component)
    {
        // Frontier: wallmount jukebox
        if (TryComp<TransformComponent>(component.AudioStream, out var xform))
            _transform.SetLocalPosition(component.AudioStream.Value, component.AudioOffset, xform);
        // End Frontier
    }

    private void PlayRecordScratch(Entity<JukeboxComponent> jukebox)
    {
        var scratch = Audio.PlayPvs(Audio.ResolveSound(RecordScratch), jukebox,
            AudioParams.Default.WithVolume(-8f).WithMaxDistance(10f).WithVariation(0.05f));

        if (scratch != null &&
            TryComp(scratch.Value.Entity, out TransformComponent? xform))
        {
            _transform.SetLocalPosition(scratch.Value.Entity, jukebox.Comp.AudioOffset, xform);
        }
    }
    // LoneStar end
}
