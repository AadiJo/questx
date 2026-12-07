# Network telemetry checks

Checks what `NetworkTableConnection` writes to NetworkTables, in what order, and that worker and
main-thread publishing never see a half-written measurement.

The project compiles the production `NetworkTableConnection.cs` and every portable production
source (telemetry, topic constants, geometry, covariance, wire formats, the logger), and generates
the protobuf messages from `protos/` at build time. `Stubs.cs` replaces NTCore, configuration
events, camera-source creation, Unity's application version, and the local address source, so the
checks record writes instead of performing native or network I/O.

## Run

From the repository root with .NET 8:

```sh
dotnet run --project tests/network-telemetry/NetworkTelemetryChecks.csproj -c Release
```

CI runs this in the `measurement-roundtrip` job of `.github/workflows/localization-checks.yml`.

## What it checks

- **Write traces.** Five scenarios record every publisher call and flush: path, timestamp, value
  (doubles by exact bits, protobufs as bytes), order, and return value. Their SHA-256 digests must
  match `Baseline.json`. The scenarios cover no sample yet, 10 Hz telemetry gating, the 250 ms
  Limelight freshness limit, heartbeat, diagnostics, the v1 to v4 and Limelight outputs, failed v4
  writes and their log throttling, failed VIO writes, changing tag counts, and sequence and capture
  values wider than 32 bits.
- **Consistency under concurrency.** Gates pause the worker or the main thread partway through a
  publication. Each telemetry tick must see the whole previous measurement or the whole new one,
  never a mix, including when a v4 write fails. Main-thread writes must not wait on the worker's
  publication lock, and concurrent workers must keep their batches and sequence order intact.

- **`/QuestX/v2/vioMotion`.** Asserted directly instead of through a stored trace: its topic, capture
  timestamp, layout, and a sequence counted separately from `/QuestX/v2/vioQuality`, which must keep
  25 values.

These checks do not run Unity scheduling, IL2CPP, or native NTCore, and they say nothing about
timing on a headset.

## Options

| Argument | Effect |
| --- | --- |
| `--trace <file>` | Write the full current traces instead of digests, for inspection. |
| `--baseline <file>` | Record digests and a `.traces.json` sidecar. |
| `--expect-worker-blocking` | Assert the old behavior where VIO `Flush` waited on the worker; use with old sources. |
| `--allocation` | Measure managed allocation over 1,000 publications of a two-tag sample. |

`-p:NetworkSource=<dir>` compiles `MeasurementTelemetry.cs` and `LimelightTelemetry.cs` from another
directory, and `-p:ConnectionSource=<dir>` does the same for `NetworkTableConnection.cs`, for comparing
against an older version. Both can point at the same directory. Only regenerate `Baseline.json` when a change to the published output is
intended, and review the trace differences first.
