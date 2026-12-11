using Content.Shared.Shuttles.BUIStates;
using Robust.Shared.Serialization;

namespace Content.Shared._SE.ShuttleRegistrar.UI;

[Serializable, NetSerializable]
public sealed class ShuttleRegistrarWindowInterfaceState(
    HashSet<NetEntity> grids,
    NavInterfaceState navState,
    bool idPresent,
    bool hasDeed,
    string? deedShuttleName,
    HashSet<Color> availableIFFColors,
    Color? currentIFFColor
) : BoundUserInterfaceState
{
    public readonly HashSet<NetEntity> Grids = grids;
    public readonly NavInterfaceState NavState = navState;
    public readonly bool IdPresent = idPresent;
    public readonly bool HasDeed = hasDeed;
    public readonly string? DeedShuttleName = deedShuttleName;
    public readonly HashSet<Color> AvailableIFFColors = availableIFFColors;
    public readonly Color? CurrentIFFColor = currentIFFColor;
}
