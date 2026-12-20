namespace Content.Shared._SE.ShuttleRegistrar.Components;

[RegisterComponent]
public sealed partial class DeededShuttleComponent : Component
{
    [ViewVariables]
    public EntityUid? DeedHolder;
}
