using System.Diagnostics.CodeAnalysis;
using Content.Server.Access.Systems;
using Content.Server.Maps.NameGenerators;
using Content.Server.Popups;
using Content.Server.Power.Components;
using Content.Server.Preferences.Managers;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared._SE.ShuttleRegistrar.Components;
using Content.Shared._SE.ShuttleRegistrar.Events;
using Content.Shared._SE.ShuttleRegistrar.UI;
using Content.Shared.Access.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Forensics.Components;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Station;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Player;

namespace Content.Server._SE.ShuttleRegistrar.Systems;

public sealed partial class ShuttleRegistrarSystem : EntitySystem
{
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private AccessSystem _access = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private ShuttleSystem _shuttle = default!;
    [Dependency] private ItemSlotsSystem _slots = default!;
    [Dependency] private TransformSystem _transform = default!;
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private UserInterfaceSystem _userInterface = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;

    private static readonly NanotrasenNameGenerator NameGenerator = new();

    private static readonly StationConfig StationConfig = new()
    {
        StationPrototype = "StandardShuttleStation",
    };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShuttleRegistrarComponent, EntInsertedIntoContainerMessage>(OnContainerModified);
        SubscribeLocalEvent<ShuttleRegistrarComponent, EntRemovedFromContainerMessage>(OnContainerModified);

        Subs.BuiEvents<ShuttleRegistrarComponent>(ShuttleRegistrarUiKey.Key,
            subs =>
            {
                subs.Event<BoundUIOpenedEvent>(OnUIOpened);
                subs.Event<ShuttleRegistrarGridClaimMessage>(OnGridClaim);
                subs.Event<ShuttleRegistrarShuttleRenameMessage>(OnShuttleRename);
                subs.Event<ShuttleRegistrarIFFColorChangeMessage>(OnIFFColorChange);
            }
        );
    }

    private void OnContainerModified(
        EntityUid registrar,
        ShuttleRegistrarComponent registrarComp,
        ContainerModifiedMessage args
    )
    {
        if (args.Container.ID != registrarComp.IdContainerId)
            return;

        UpdateUserInterface(registrar, registrarComp);
    }

    private void OnUIOpened(EntityUid registrar, ShuttleRegistrarComponent registrarComp, BoundUIOpenedEvent args)
    {
        UpdateUserInterface(registrar, registrarComp);
    }

    private void OnGridClaim(
        EntityUid registrar,
        ShuttleRegistrarComponent registrarComp,
        ShuttleRegistrarGridClaimMessage args
    )
    {
        if (args.Actor is not { Valid: true } user)
            return;

        var idCardUid = _slots.GetItemOrNull(registrar, registrarComp.IdContainerId);

        if (!TryComp<IdCardComponent>(idCardUid, out var idComp)
            || idCardUid is not { Valid: true } idCard)
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-no-id"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        if (TryGetShuttle(idCard, out var _, out var idShuttleName, out var _))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(
                Loc.GetString("shuttle-registrar-id-already-deeded", ("shuttleName", idShuttleName)),
                registrar,
                user
            );
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        var name = args.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-invalid-name"), registrar, user);
            return;
        }

        if (name.Length > registrarComp.MaxShuttleNameLength)
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-too-long-name"), registrar, user);
            return;
        }

        if (!TryGetEntity(args.Grid, out var gridUid)
            || gridUid.Value is not { Valid: true } grid
            || !GridClaimable(registrar, registrarComp, grid))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-not-claimable-grid"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        var shuttleCode = NameGenerator.FormatName("{1}");
        var fullName = $"{name} {shuttleCode}";

        var station = _station.InitializeNewStation(StationConfig, [grid], fullName);

        var holderComp = EnsureComp<ShuttleDeedHolderComponent>(idCard);
        holderComp.Shuttle = grid;
        holderComp.ShuttleName = name;
        holderComp.ShuttleCode = shuttleCode;

        var shuttleComp = EnsureComp<DeededShuttleComponent>(grid);
        shuttleComp.DeedHolder = idCard;

        if (TryComp<AccessComponent>(idCard, out var accessComp))
            _access.TrySetTags(idCard, [.. accessComp.Tags, .. registrarComp.NewAccessLevels], accessComp);

        if (TryComp<StationRecordsComponent>(station, out var recordsComp)
            && TryComp<ActorComponent>(user, out var actorComp))
        {
            var prefs = _preferences.GetPreferences(actorComp.PlayerSession.UserId);
            var profile = prefs.SelectedCharacter;

            var fingerprint = TryComp<FingerprintComponent>(user, out var fingerprintComp)
                ? fingerprintComp.Fingerprint
                : null;

            var dna = TryComp<DnaComponent>(user, out var dnaComp)
                ? dnaComp.DNA
                : null;

            _records.CreateGeneralRecord(
                (station, recordsComp),
                idCard,
                idComp.FullName ?? Loc.GetString("generic-unknown-title"),
                profile.Age,
                profile.Species,
                profile.Gender,
                registrarComp.RecordJob,
                fingerprint,
                dna,
                profile
            );
        }

        _audio.PlayPvs(registrarComp.ConfirmSound, registrar);
        _popup.PopupEntity(Loc.GetString("shuttle-registrar-grid-claimed", ("shuttleName", fullName)), registrar, user);

        UpdateUserInterface(registrar, registrarComp);
    }

    private void OnShuttleRename(
        EntityUid registrar,
        ShuttleRegistrarComponent registrarComp,
        ShuttleRegistrarShuttleRenameMessage args
    )
    {
        if (args.Actor is not { Valid: true } user)
            return;

        var idCard = _slots.GetItemOrNull(registrar, registrarComp.IdContainerId);

        if (!HasComp<IdCardComponent>(idCard))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-no-id"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        if (!TryGetShuttle(idCard, out var shuttle, out var _, out var holderComp))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-no-deed"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        var name = args.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-invalid-name"), registrar, user);
            return;
        }

        if (name.Length > registrarComp.MaxShuttleNameLength)
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-too-long-name"), registrar, user);
            return;
        }

        var station = _station.GetOwningStation(shuttle.Value);

        if (!Exists(station))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-invalid-shuttle"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        var oldFullName = $"{holderComp.ShuttleName} {holderComp.ShuttleCode}";
        var fullName = $"{name} {holderComp.ShuttleCode}";

        _station.RenameStation(station.Value, fullName, false);
        _meta.SetEntityName(shuttle.Value, fullName);

        holderComp.ShuttleName = name;

        _audio.PlayPvs(registrarComp.ConfirmSound, registrar);
        _popup.PopupEntity(
            Loc.GetString("shuttle-registrar-shuttle-renamed", ("oldName", oldFullName), ("newName", fullName)),
            registrar,
            user
        );

        UpdateUserInterface(registrar, registrarComp);
    }

    private void OnIFFColorChange(
        EntityUid registrar,
        ShuttleRegistrarComponent registrarComp,
        ShuttleRegistrarIFFColorChangeMessage args
    )
    {
        if (args.Actor is not { Valid: true } user)
            return;

        var idCard = _slots.GetItemOrNull(registrar, registrarComp.IdContainerId);

        if (!HasComp<IdCardComponent>(idCard))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-no-id"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        if (!TryGetShuttle(idCard, out var shuttle, out var _, out var _))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-no-deed"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        if (args.IFFColor != ShuttleRegistrarComponent.IFFDefaultColor
            && !GetAvailableIFFColors(registrarComp, idCard).Contains(args.IFFColor))
        {
            _audio.PlayPvs(registrarComp.ErrorSound, registrar);
            _popup.PopupEntity(Loc.GetString("shuttle-registrar-iff-not-available"), registrar, user);
            UpdateUserInterface(registrar, registrarComp);
            return;
        }

        _shuttle.SetIFFColor(shuttle.Value, args.IFFColor);

        _audio.PlayPvs(registrarComp.ConfirmSound, registrar);
        _popup.PopupEntity(Loc.GetString("shuttle-registrar-iff-changed"), registrar, user);

        UpdateUserInterface(registrar, registrarComp);
    }

    private void UpdateUserInterface(EntityUid registrar, ShuttleRegistrarComponent? registrarComp)
    {
        if (!Resolve(registrar, ref registrarComp)
            || !_userInterface.HasUi(registrar, ShuttleRegistrarUiKey.Key))
            return;

        var claimableGrids = GetClaimableGrids(registrar, registrarComp);

        var registrarTransform = Transform(registrar);
        var navState = new NavInterfaceState(
            registrarComp.Range,
            GetNetCoordinates(registrarTransform.Coordinates),
            registrarTransform.LocalRotation,
            []
        );

        var idCard = _slots.GetItemOrNull(registrar, registrarComp.IdContainerId);
        var idPresent = Exists(idCard);

        HashSet<Color> availableIFFColors;
        Color? currentIFFColor;

        if (TryGetShuttle(idCard, out var shuttle, out var shuttleName, out var _))
        {
            availableIFFColors = GetAvailableIFFColors(registrarComp, idCard);
            currentIFFColor = _shuttle.GetIFFColor(shuttle.Value);
        }
        else
        {
            availableIFFColors = [];
            currentIFFColor = null;
        }

        var hasDeed = Exists(shuttle);

        var state = new ShuttleRegistrarWindowInterfaceState(
            claimableGrids,
            navState,
            idPresent,
            hasDeed,
            shuttleName,
            availableIFFColors,
            currentIFFColor
        );

        _userInterface.SetUiState(registrar, ShuttleRegistrarUiKey.Key, state);
    }

    private bool TryGetShuttle(
        [NotNullWhen(true)] EntityUid? idCard,
        [NotNullWhen(true)] out EntityUid? shuttle,
        [NotNullWhen(true)] out string? shuttleName,
        [NotNullWhen(true)] out ShuttleDeedHolderComponent? holderComp
    )
    {
        if (TryComp(idCard, out holderComp)
            && Exists(holderComp.Shuttle))
        {
            shuttle = holderComp.Shuttle.Value;
            shuttleName = MetaData(holderComp.Shuttle.Value).EntityName;
            return true;
        }

        shuttle = null;
        shuttleName = null;
        return false;
    }

    private bool GridClaimable(
        EntityUid registrar,
        ShuttleRegistrarComponent registrarComp,
        EntityUid grid
    )
    {
        if (HasComp<DeededShuttleComponent>(grid)
            || Exists(_station.GetOwningStation(grid)))
            return false;

        var registrarTransform = Transform(registrar);
        var consoleQuery =
            EntityQueryEnumerator<ShuttleConsoleComponent, ApcPowerReceiverComponent, TransformComponent>();

        while (consoleQuery.MoveNext(out var _, out var _, out var apcComp, out var consoleTransform))
        {
            if (consoleTransform.GridUid != grid
                || !apcComp.Powered)
                continue;

            if (_transform.InRange(consoleTransform.Coordinates, registrarTransform.Coordinates, registrarComp.Range))
                return true;
        }

        return false;
    }

    private HashSet<NetEntity> GetClaimableGrids(
        EntityUid registrar,
        ShuttleRegistrarComponent registrarComp
    )
    {
        var claimableGrids = new HashSet<NetEntity>();
        var registrarTransform = Transform(registrar);
        var consoleQuery =
            EntityQueryEnumerator<ShuttleConsoleComponent, ApcPowerReceiverComponent, TransformComponent>();

        while (consoleQuery.MoveNext(out var _, out var _, out var apcComp, out var consoleTransform))
        {
            if (!apcComp.Powered
                || !Exists(consoleTransform.GridUid))
                continue;

            var grid = consoleTransform.GridUid.Value;

            if (HasComp<DeededShuttleComponent>(grid)
                || Exists(_station.GetOwningStation(grid)))
                continue;

            if (!_transform.InRange(consoleTransform.Coordinates, registrarTransform.Coordinates, registrarComp.Range))
                continue;

            claimableGrids.Add(GetNetEntity(grid));
        }

        return claimableGrids;
    }

    private HashSet<Color> GetAvailableIFFColors(
        ShuttleRegistrarComponent registrarComp,
        EntityUid? idCard
    )
    {
        var colors = new HashSet<Color>();

        if (!TryComp<AccessComponent>(idCard, out var accessComp))
            return colors;

        foreach (var (color, accessTags) in registrarComp.IFFColorsAccess)
        {
            foreach (var access in accessTags)
            {
                if (accessComp.Tags.Contains(access))
                {
                    colors.Add(color);
                    break;
                }
            }
        }

        return colors;
    }
}
