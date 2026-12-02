using Content.Shared.Audio.Jukebox;
using Robust.Client.Audio;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;
using Robust.Shared.Containers; // Frontier

namespace Content.Client.Audio.Jukebox;

public sealed class JukeboxBoundUserInterface : BoundUserInterface
{
    [Dependency] private readonly IPrototypeManager _protoManager = default!;

    [ViewVariables]
    private JukeboxMenu? _menu;

    public JukeboxBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<JukeboxMenu>();

        _menu.OnPlayPressed += args =>
        {
            if (args)
            {
                SendMessage(new JukeboxPlayingMessage());
            }
            else
            {
                SendMessage(new JukeboxPauseMessage());
            }
        };

        _menu.OnStopPressed += () =>
        {
            SendMessage(new JukeboxStopMessage());
        };

        _menu.OnSongSelected += SelectSong;

        // Frontier: Shuffle & Repeat
        _menu.OnModeChanged += playbackMode =>
        {
            SendMessage(new JukeboxSetPlaybackModeMessage(playbackMode));
        };
        // End Frontier: Shuffle & Repeat

        Reload();
    }

    /// <summary>
    /// Reloads the attached menu if it exists.
    /// </summary>
    public void Reload()
    {
        if (_menu == null || !EntMan.TryGetComponent(Owner, out JukeboxComponent? jukebox))
            return;

        PopulateMusic();
        _menu.SetAudioStream(jukebox.AudioStream);

        if (_protoManager.TryIndex(jukebox.SelectedSongId, out var songProto))
        {
            var length = EntMan.System<AudioSystem>().GetAudioLength(songProto.Path.Path.ToString());
            _menu.SetSelectedSong(songProto.Name, (float)length.TotalSeconds);
        }
        else
        {
            _menu.SetSelectedSong(string.Empty, 0f);
        }
    }

    public void PopulateMusic()
    {
        //_menu?.Populate(_protoManager.EnumeratePrototypes<JukeboxPrototype>());
        // Frontier: Music Discs
        if (!EntMan.TryGetComponent<ContainerManagerComponent>(Owner, out var containers))
            return;

        List<(string RecordName, IEnumerable<JukeboxPrototype> Tracks)> records = new();

        foreach (var container in containers.Containers.Values)
        {
            foreach (var ent in container.ContainedEntities)
            {
                if (!EntMan.TryGetComponent(ent, out JukeboxContainerComponent? tracklist))
                    continue;

                List<JukeboxPrototype> tracks = new();
                foreach (var trackID in tracklist.Tracks)
                {
                    if (_protoManager.TryIndex<JukeboxPrototype>(trackID, out var track))
                        tracks.Add(track);
                }

                if (tracks.Count == 0)
                    continue;

                var recordName = EntMan.TryGetComponent<MetaDataComponent>(ent, out var metadata)
                    ? metadata.EntityName
                    : "Record";
                records.Add((recordName, tracks));
            }
        }

        _menu?.Populate(records);
        // End Frontier: Music Discs
    }

    public void SelectSong(ProtoId<JukeboxPrototype> songid)
    {
        SendMessage(new JukeboxSelectedMessage(songid));
    }

    // Frontier: Shuffle & Repeat
    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        _menu?.UpdateState(state);
    }
    // End Frontier
}

