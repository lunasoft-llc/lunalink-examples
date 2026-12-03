using LunaLink;

namespace LunaLink.Examples;

/// <summary>Tags shared by the Master and Node examples. Both sides must use the same IDs.</summary>
internal static class DemoTags
{
    public static readonly Guid TemperatureId = Guid.Parse("a82dfaa9-b4aa-46ad-9b41-91a92f976001");
    public static readonly Guid PressureId = Guid.Parse("a82dfaa9-b4aa-46ad-9b41-91a92f976002");

    /// <summary>The only writable tag. The Master writes it, the Node regulates temperature around it.</summary>
    public static readonly Guid SetpointId = Guid.Parse("a82dfaa9-b4aa-46ad-9b41-91a92f976003");

    public const string TemperatureName = "demo.temperature";
    public const string PressureName = "demo.pressure";
    public const string SetpointName = "demo.setpoint";

    public const double SetpointMin = 0;
    public const double SetpointMax = 100;
    public const double DefaultSetpoint = 24;

    /// <summary>
    /// Tag metadata the Node reports in its inventory. The Master reads it with <c>LunaLinkNodeTracker.BrowseAsync</c>
    /// (protocol 2.0, capability <c>browse-v1</c>), so it needs no configuration of its own.
    /// </summary>
    public static LunaLinkTagInventory[] Inventory() =>
    [
        Tag(TemperatureId, TemperatureName, "Process temperature, follows the setpoint", "°C", "Demo/Oven/Temperature", -20, 120, false),
        Tag(PressureId, PressureName, "Line pressure", "bar", "Demo/Oven/Pressure", 0, 2, false),
        Tag(SetpointId, SetpointName, "Temperature setpoint, written by the Master", "°C", "Demo/Oven/Setpoint", SetpointMin, SetpointMax, true),
    ];

    private static LunaLinkTagInventory Tag(Guid id, string name, string description, string unit, string path,
        double low, double high, bool writable) =>
        new(id.ToString(), name, description, unit, null, (byte)LunaLinkQuality.Good, nameof(LunaLinkDataType.Float64), 0)
        {
            Path = path, RangeLow = low, RangeHigh = high, Writable = writable
        };
}
