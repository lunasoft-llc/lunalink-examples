using System.Collections.Concurrent;
using LunaLink;

namespace LunaLink.Examples.Node;

/// <summary>Current tag values of the demo node, shared by the UI and the LunaLink callback.</summary>
internal sealed class NodeState
{
    private readonly ConcurrentDictionary<Guid, LunaLinkTagSnapshot> _values = new();

    public NodeState() => SetSetpoint(DemoTags.DefaultSetpoint);

    public IReadOnlyCollection<LunaLinkTagSnapshot> Values => _values.Values.ToArray();
    public void Set(LunaLinkTagSnapshot value) => _values[value.TagId] = value;

    public double Setpoint =>
        _values.TryGetValue(DemoTags.SetpointId, out var s) && s.Value is double value ? value : DemoTags.DefaultSetpoint;

    public void SetSetpoint(double value) => Set(new LunaLinkTagSnapshot
    {
        TagId = DemoTags.SetpointId,
        TagName = DemoTags.SetpointName,
        Value = value,
        Quality = LunaLinkQuality.Good,
        Timestamp = DateTimeOffset.UtcNow,
        DataType = LunaLinkDataType.Float64
    });
}
