# Network telemetry checks

Checks what `NetworkTableConnection` writes to NetworkTables, in what order, and that worker and
main-thread publishing never see a half-written measurement.

The project compiles the production `NetworkTableConnection.cs`, `MeasurementTelemetry.cs`, and
`LimelightTelemetry.cs` with the real topic constants and generated protobuf messages. It reuses
the `tests/measurement-checks` project for geometry, covariance, and wire-format classes.
`Stubs.cs` replaces NTCore, configuration events, camera-source creation, logging, Unity's
application version, and the local address source, so the checks record writes instead of
performing native or network I/O.

## Run

Generate the C# protobuf classes in `unity/Assets/QuestX/Generated` first (see
`tests/measurement-checks/README.md`). Then, from the repository root with .NET 8:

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

These checks do not run Unity scheduling, IL2CPP, or native NTCore, and they say nothing about
timing on a headset.

## Options

| Argument | Effect |
| --- | --- |
| `--trace <file>` | Write the full current traces instead of digests, for inspection. |
| `--baseline <file>` | Record digests and a `.traces.json` sidecar. |
| `--expect-worker-blocking` | Assert the old behavior where VIO `Flush` waited on the worker; use with old sources. |
| `--allocation` | Measure managed allocation over 1,000 publications of a two-tag sample. |

`-p:NetworkSource=<dir>` compiles the three production files from another directory, for comparing
against an older version. Only regenerate `Baseline.json` when a change to the published output is
intended, and review the trace differences first.
