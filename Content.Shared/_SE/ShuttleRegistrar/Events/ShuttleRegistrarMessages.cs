using Robust.Shared.Serialization;

namespace Content.Shared._SE.ShuttleRegistrar.Events;

[Serializable, NetSerializable]
public sealed class ShuttleRegistrarGridClaimMessage(NetEntity grid, string name) : BoundUserInterfaceMessage
{
    public readonly NetEntity Grid = grid;
    public readonly string Name = name;
}

[Serializable, NetSerializable]
public sealed class ShuttleRegistrarShuttleRenameMessage(string name) : BoundUserInterfaceMessage
{
    public readonly string Name = name;
}

[Serializable, NetSerializable]
public sealed class ShuttleRegistrarIFFColorChangeMessage(Color iffColor) : BoundUserInterfaceMessage
{
    public readonly Color IFFColor = iffColor;
}
