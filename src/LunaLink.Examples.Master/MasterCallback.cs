using LunaLink;
using Microsoft.Extensions.Logging;

namespace LunaLink.Examples.Master;

internal sealed class MasterCallback(MasterEvents events, ILogger<MasterCallback> logger) : ILunaLinkServerCallback
{
    public Task OnNodeHelloAsync(string nodeId, string nodeName, string remoteEndpoint, CancellationToken ct)
    {
        // LunaLink also calls this on every heartbeat with an empty node name, so a host can refresh a
        // "last seen" timestamp. Only a real Hello carries the name.
        if (string.IsNullOrEmpty(nodeName)) return Task.CompletedTask;

        logger.LogInformation("Node connected: {NodeName} ({NodeId}) from {RemoteEndpoint}", nodeName, nodeId, remoteEndpoint);
        return Task.CompletedTask;
    }

    public Task ProcessDataPointAsync(Guid tagId, string? tagName, object? value,
        LunaLinkQuality quality, DateTimeOffset timestamp, LunaLinkDataType dataType)
    {
        events.RaiseTagReceived(new TagReading(
            tagId, tagName ?? tagId.ToString(), value, quality.ToString(), timestamp, dataType.ToString()));
        logger.LogInformation("Tag {TagName} = {Value} ({Quality})", tagName ?? tagId.ToString(), value, quality);
        return Task.CompletedTask;
    }

    public Task<List<LunaLinkTagSnapshot>> GetSnapshotAsync(IEnumerable<Guid>? tagIds, CancellationToken ct) =>
        Task.FromResult(new List<LunaLinkTagSnapshot>());

    /// <summary>
    /// Called when a node sends a sequence the Master did not expect, for example after the node lost part of its
    /// outbox. LunaLink recovers on its own by accepting a full-state baseline; this hook is for monitoring.
    /// </summary>
    public Task OnSequenceGapAsync(string nodeId, long expectedSequence, long receivedSequence, CancellationToken ct)
    {
        logger.LogWarning("Sequence gap on node {NodeId}: expected {Expected}, received {Received}. Waiting for a full-state resync.",
            nodeId, expectedSequence, receivedSequence);
        return Task.CompletedTask;
    }
}
