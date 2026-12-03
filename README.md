# LunaLink Examples

[![Build](https://github.com/lunasoft-llc/lunalink-examples/actions/workflows/build.yml/badge.svg)](https://github.com/lunasoft-llc/lunalink-examples/actions/workflows/build.yml)
[![NuGet](https://img.shields.io/nuget/v/LunaLink?logo=nuget)](https://www.nuget.org/packages/LunaLink/)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/examples-MIT-22c55e.svg)](LICENSE)
[![Downloads](https://img.shields.io/nuget/dt/LunaLink?logo=nuget&label=downloads)](https://www.nuget.org/packages/LunaLink/)
[![Metrics](https://img.shields.io/badge/metrics-OpenTelemetry%20%2B%20Grafana-F46800?logo=grafana&logoColor=white)](#metrics-and-grafana-dashboard)

Other nodes: [![PyPI](https://img.shields.io/pypi/v/lunalink?logo=pypi&logoColor=white&label=python)](https://pypi.org/project/lunalink/) [![Go Reference](https://pkg.go.dev/badge/github.com/lunasoft-llc/lunalink-go.svg)](https://pkg.go.dev/github.com/lunasoft-llc/lunalink-go) [![ESP32](https://components.espressif.com/components/lunasoft/lunalink/badge.svg)](https://components.espressif.com/components/lunasoft/lunalink)

Official, runnable Windows Forms examples for integrating the [LunaLink](https://www.nuget.org/packages/LunaLink/) node-to-master protocol into a .NET application.

The repository contains only example application code. LunaLink is installed as a NuGet dependency; its proprietary source code is not included or exposed.

## What you will learn

- Start and stop a LunaLink Master listener.
- Connect and disconnect an edge Node.
- Publish typed telemetry batches.
- Receive live tag values on the Master.
- Send a remote write from the Master and read back its result (`Succeeded`, `Failed`, `Expired` or `Unknown`).
- Validate and reject writes on the Node.
- Track which nodes are connected, including disconnects and reconnects.
- Observe connection, acknowledgement, retry, and application events.
- Configure authentication, receive limits for constrained nodes, and prepare the transport for TLS/mTLS.
- Process each batch as a whole with `ProcessBatchAsync` (LunaLink 2.0).
- Browse a node's tags with their units, ranges and descriptions, without configuring them on the Master (LunaLink 2.0).
- Watch LunaLink metrics in a ready-made Grafana dashboard.

## Included applications

| Application | Role | Demonstrates |
|---|---|---|
| `LunaLink.Examples.Master` | Master | TCP listener, live node status from `LunaLinkNodeTracker`, live tag table, remote setpoint write with result, structured logs |
| `LunaLink.Examples.Node` | Node | Master connection, simulated process that follows a writable setpoint, snapshots, validated remote-write callback, structured logs |

Both applications use the same compact visual system and expose explicit lifecycle controls.

## Architecture

<img src="docs/assets/lunalink-protocol-flow.svg" width="100%" alt="LunaLink session flow: Hello handshake, sequenced TagDelta batches with acknowledgements, durable outbox while the link is down, ordered replay after reconnect, and Master write commands answered with a result" />

The examples run every step on one machine. To see steps 3–4, stop listening on the Master while the Node publishes, then start it again; see [Offline buffering](#offline-buffering).

The Node publishes three simulated `Float64` tags. The IDs are defined once in `src/Shared/DemoTags.cs` and used by both applications.

| Tag | Unit | Writable | Stable demo ID |
|---|---|---|---|
| `demo.temperature` | °C | No | `a82dfaa9-b4aa-46ad-9b41-91a92f976001` |
| `demo.pressure` | bar | No | `a82dfaa9-b4aa-46ad-9b41-91a92f976002` |
| `demo.setpoint` | °C | Yes, 0–100 | `a82dfaa9-b4aa-46ad-9b41-91a92f976003` |

The simulated temperature stays within ±0.8 °C of the setpoint, so a write from the Master is visible on both screens within a second.

## Requirements

- Windows 10 or later
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Network access to NuGet.org during the first restore
- TCP port `7788` available locally

Confirm the SDK:

```powershell
dotnet --version
```

## Quick start

Clone the examples and restore dependencies:

```powershell
git clone https://github.com/lunasoft-llc/lunalink-examples.git
cd lunalink-examples
dotnet restore .\LunaLink.Examples.slnx
```

Open two terminals from the repository root.

### 1. Start the Master

```powershell
dotnet run --project .\src\LunaLink.Examples.Master
```

Click **Start listening**. The status changes to `LISTENING • 7788`.

### 2. Start the Node

```powershell
dotnet run --project .\src\LunaLink.Examples.Node
```

Click **Connect**, wait for `CONNECTED`, then click **Start publishing**.

### 3. Verify the result

The Master should show:

- `NODE CONNECTED` and the Node's name, ID and address;
- `demo.temperature`, `demo.pressure` and `demo.setpoint` in the live-tag table;
- continuously updated values and timestamps;
- connection and acknowledgement activity in the log panel, with one line per batch and its sequence number.

Click **Browse tags**. The Master asks the Node for its tag list, and the **Unit** and **Description** columns fill in (for example `°C` and `Temperature setpoint, written by the Master (range 0 to 100, writable)`). The Master has no tag configuration of its own: the Node describes its tags in `NodeCallback.GetInventoryAsync`.

### 4. Write a setpoint

In the Master's **Remote write** panel, choose a value and click **Write setpoint**. The result appears next to the button, for example `Succeeded • 30.0 °C • command 3f2a9c1e`. Within a second the Node's temperature follows the new setpoint, and the Master's table shows both new values.

Writes outside 0–100 °C are rejected by the Node and reported as `Failed`. LunaLink gives each write a command ID; the Node executes each ID once, so a retried command is never applied twice.

### 5. Disconnect

Click **Disconnect** on the Node. The Master returns to `LISTENING • 7788` within a second. Use **Stop publishing**, **Disconnect**, and **Stop listening** for a clean shutdown. Closing either window also stops its LunaLink background service.

## Configuration

Configuration lives in each application's `appsettings.json` and binds to `LunaLinkOptions`.

### Master

```json
{
  "LunaLink": {
    "Port": 7788,
    "AuthToken": "change-me-local-only",
    "HandshakeTimeoutSeconds": 10
  },
  "Metrics": {
    "OtlpEndpoint": "http://localhost:9090/api/v1/otlp/v1/metrics"
  }
}
```

`Metrics:OtlpEndpoint` is where both applications push their LunaLink metrics; see [Metrics and Grafana dashboard](#metrics-and-grafana-dashboard). Set it to an empty string to turn the export off.

### Node

```json
{
  "LunaLink": {
    "MasterHost": "127.0.0.1",
    "Port": 7788,
    "NodeId": "winforms-demo-node",
    "NodeName": "WinForms Demo Node",
    "AuthToken": "change-me-local-only",
    "AcceptCompressedFrames": true,
    "MaxReceivePayloadBytes": 65536
  }
}
```

| Setting | Application | Purpose |
|---|---|---|
| `MasterHost` | Node | Master hostname or IP address |
| `Port` | Both | LunaLink TCP port; default is `7788` |
| `NodeId` | Node | Stable unique identity. If two nodes use the same ID, the newer connection replaces the older one |
| `NodeName` | Node | Human-readable name shown by the Master |
| `AuthToken` | Both | Shared authentication secret; values must match |
| `HandshakeTimeoutSeconds` | Master | A connection that does not authenticate within this time is closed |
| `AcceptCompressedFrames` | Node | `false` asks the Master never to send compressed frames |
| `MaxReceivePayloadBytes` | Node | Largest frame payload the Node accepts (minimum 512). The Master splits larger snapshots and broadcasts |
| `UseTls` | Both | Enables TLS transport |

`AcceptCompressedFrames` and `MaxReceivePayloadBytes` are how small devices with little memory join a LunaLink network. The demo Node sets a 64 KiB limit so you can see the negotiation in the Master log: `Node 'winforms-demo-node' negotiated compression=True, max payload=65536 bytes`.

To connect from another machine, replace `127.0.0.1` with the Master's reachable address and allow inbound TCP `7788` in the Master's firewall.

## TLS and mutual TLS

The examples use plain TCP only for local development. For any non-local or untrusted network, enable TLS and use secrets outside committed configuration.

Master settings:

```json
{
  "LunaLink": {
    "Port": 7788,
    "UseTls": true,
    "CertificatePath": "certs/master.pfx",
    "CertificatePassword": "load-from-a-secret-provider",
    "ClientCertificateRequired": true
  }
}
```

Node settings:

```json
{
  "LunaLink": {
    "MasterHost": "master.example.com",
    "Port": 7788,
    "UseTls": true,
    "ValidateServerCertificate": true,
    "ClientCertificatePath": "certs/node.pfx",
    "ClientCertificatePassword": "load-from-a-secret-provider"
  }
}
```

Never disable server-certificate validation outside a controlled development environment.

## Offline buffering

If the link drops while the Node publishes, the Node shows `OFFLINE` and keeps publishing. LunaLink writes every batch to its durable SQLite outbox and, after reconnecting, replays the batches in order; the Master applies them once each.

The example stops publishing after an explicit **Disconnect**, so nothing is buffered in that case.

## Metrics and Grafana dashboard

LunaLink publishes metrics on the `LunaLink` meter. Both applications export them with OpenTelemetry over OTLP, and `monitoring/` starts Prometheus and Grafana with a provisioned dashboard. It needs Docker.

```powershell
cd monitoring
docker compose up -d
```

Start the Master and the Node, then open <http://localhost:3000>. The **LunaLink** dashboard opens as the home page and shows:

- **Master**: connected nodes, values, batches and events per second, sequence gaps, duplicates and resyncs, disconnects by reason, rejected `Hello` attempts by reason, write results by status, and values dropped for slow subscribers.
- **Node**: connection state, outbox depth and age of the oldest unacknowledged batch, history backlog, reconnects, and acknowledgement latency (p50, p95, p99).

To see recovery on the dashboard, stop listening on the Master for a minute while the Node publishes: the outbox depth rises, then drains after **Start listening**.

Prometheus receives the metrics on its OTLP endpoint (`--web.enable-otlp-receiver`), so no scrape configuration is needed. Both containers listen on `127.0.0.1` only and Grafana allows anonymous read-only access, which is meant for a local demo. Stop them with `docker compose down`.

In your own application, add the meter to any OpenTelemetry pipeline with `AddMeter(LunaLinkTelemetry.Name)`; the dashboard in `monitoring/grafana/dashboards/lunalink.json` works with any Prometheus that holds those metrics.

## Code guide

### Master

- `Program.cs` configures dependency injection and application lifetime.
- `MasterServerController.cs` owns repeatable listener start/stop behavior.
- `MasterCallback.cs` receives node registration, whole batches through `ProcessBatchAsync`, and sequence-gap notifications. LunaLink acknowledges a batch only after `ProcessBatchAsync` returns.
- `MasterEvents.cs` safely bridges protocol callbacks into the UI.
- `MainForm.cs` renders status, live values, controls, and logs. It reads connected nodes from `LunaLinkNodeTracker` once per second, sends the setpoint with `SendWriteCommandWithResultAsync`, and reads tag metadata with `BrowseAsync`.

### Node

- `Program.cs` configures the LunaLink client dependencies.
- `NodeClientController.cs` owns connect/disconnect and publishing access.
- `NodeCallback.cs` supplies snapshots and the tag inventory (`GetInventoryAsync`), and validates remote writes: only `demo.setpoint` within 0–100 °C is accepted.
- `NodeState.cs` stores the current demo values, including the setpoint.
- `MainForm.cs` simulates the process and publishes one telemetry batch per second.

### Shared

- `src/Shared/DemoTags.cs` defines the tag IDs, names, setpoint range and tag metadata (unit, description, path, range) used by both applications.
- `src/Shared/UiTheme.cs` keeps both applications visually consistent.
- `UiLogProvider.cs` sends standard `Microsoft.Extensions.Logging` events to the activity console.

## Extending the examples

To add a tag:

1. Give it a stable `Guid` in `DemoTags` and an entry in `DemoTags.Inventory`.
2. Store its current `LunaLinkTagSnapshot`.
3. Add it to the batch passed to `SendAsync`.
4. Keep its declared `LunaLinkDataType` consistent with its value.

`NodeCallback.WriteTagAsync` is the extension point for Master-to-Node writes. A real application must validate authorization, value range, operating state, and device feedback before accepting a control command.

## Troubleshooting

### `Connection refused` or repeated retry logs

- Start the Master listener before connecting the Node.
- Confirm both applications use the same port.
- Check that no other process owns port `7788`:

```powershell
Get-NetTCPConnection -LocalPort 7788 -ErrorAction SilentlyContinue
```

### Authentication is rejected

Confirm that `AuthToken` is identical in both `appsettings.json` files. Restart both applications after changing configuration.

### No tags appear

- Wait until the Node status shows `CONNECTED`.
- Click **Start publishing**.
- Check both activity logs for serialization or acknowledgement errors.

### `Outbox is not initialized`

Restore and build the current repository version. Current LunaLink versions initialize the outbox automatically during Node startup.

### The write result is `Failed` or `Unknown`

- `Failed`: the Node rejected the value (outside 0–100 °C) or the tag is not writable. The Node's log states the reason.
- `Unknown`: the Node did not answer within five seconds, usually because it disconnected. LunaLink does not retry automatically. Check the Node before writing again.

### The Master still shows the Node after it disconnected

Use LunaLink 1.1.3 or later. Earlier versions did not close the connection when a client was stopped, so the Master only noticed when the Node process exited.

### Port `7788` is already in use

Stop the other listener or choose the same unused port in both applications.

### Certificate errors

Verify the PFX path/password, certificate validity, hostname/SAN, trust chain, and client-certificate requirement. Do not bypass validation as a production fix.

## Build and validation

```powershell
dotnet restore .\LunaLink.Examples.slnx
dotnet build .\LunaLink.Examples.slnx -c Release --no-restore
```

The GitHub Actions workflow performs the same restore and Release build on Windows for pushes and pull requests targeting `main`.

## Security

- The committed token is for loopback development only.
- Never commit production tokens, certificate passwords, private certificates, or unsanitized logs.
- Keep safety interlocks and emergency protection in the PLC or dedicated hardware, not in a desktop example.
- Validate and audit every remote write in a production integration.
- Report vulnerabilities privately as described in [SECURITY.md](SECURITY.md).

## Scope

These examples demonstrate integration mechanics; they are not a production SCADA application, historian, alarm system, or safety controller. Production deployments require application-specific persistence, authorization, observability, certificate management, recovery testing, and hardware acceptance.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request. Reproducible example bugs can be submitted through the included GitHub issue template.

## Support

- LunaLink package: [NuGet.org](https://www.nuget.org/packages/LunaLink/)
- LunaLink source and protocol specification: [lunasoft-llc/lunalink](https://github.com/lunasoft-llc/lunalink)
- Example issues: [GitHub Issues](https://github.com/lunasoft-llc/lunalink-examples/issues)

## License

The source code in this examples repository is available under the [MIT License](LICENSE). LunaLink itself is MIT licensed as well since version 1.2.0.
