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
}
