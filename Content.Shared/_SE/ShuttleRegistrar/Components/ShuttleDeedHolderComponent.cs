namespace Content.Shared._SE.ShuttleRegistrar.Components;

[RegisterComponent]
public sealed partial class ShuttleDeedHolderComponent : Component
{
    [ViewVariables]
    public EntityUid? Shuttle;

    [ViewVariables]
    public string ShuttleName;

    [ViewVariables]
    public string ShuttleCode;
}
