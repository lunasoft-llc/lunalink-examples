using LunaLink;
using Microsoft.Extensions.Logging;

namespace LunaLink.Examples.Node;

internal sealed class NodeCallback(NodeState state, ILogger<NodeCallback> logger) : ILunaLinkClientCallback
{
    public Task<List<LunaLinkTagSnapshot>> GetSnapshotAsync(IEnumerable<Guid>? tagIds, CancellationToken ct)
    {
        var filter = tagIds?.ToHashSet();
        var values = state.Values.Where(x => filter is null || filter.Contains(x.TagId)).ToList();
        return Task.FromResult(values);
    }

    public Task ProcessDataPointAsync(Guid tagId, string? tagName, object? value,
        LunaLinkQuality quality, DateTimeOffset timestamp, LunaLinkDataType dataType) => Task.CompletedTask;

    /// <summary>
    /// Called when the Master sends a write command. LunaLink makes it idempotent: a command ID that was
    /// already handled returns its stored result instead of calling this method again.
    /// Returning false reports the write as Failed to the Master.
    /// </summary>
    public Task<bool> WriteTagAsync(Guid tagId, string? tagName, object? value, CancellationToken ct)
    {
        if (tagId != DemoTags.SetpointId)
        {
            logger.LogWarning("Write rejected: {TagName} is a measurement and cannot be written.", tagName ?? tagId.ToString());
            return Task.FromResult(false);
        }

        if (value is not double setpoint || setpoint < DemoTags.SetpointMin || setpoint > DemoTags.SetpointMax)
        {
            logger.LogWarning("Write rejected: setpoint {Value} is outside {Min}–{Max}.", value, DemoTags.SetpointMin, DemoTags.SetpointMax);
            return Task.FromResult(false);
        }

        state.SetSetpoint(setpoint);
        logger.LogInformation("Setpoint changed by Master to {Setpoint:F1} °C.", setpoint);
        return Task.FromResult(true);
    }

    public Task<int> GetConnectedDeviceCountAsync(CancellationToken ct) => Task.FromResult(1);

    /// <summary>Tag list with units, ranges and descriptions. LunaLink also uses it to answer a browse from the Master.</summary>
    public Task<LunaLinkInventory> GetInventoryAsync(CancellationToken ct) =>
        Task.FromResult(new LunaLinkInventory([], DemoTags.Inventory()));
}
