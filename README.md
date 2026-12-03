# QuestX

QuestX runs on a Meta Quest 3 or 3S mounted on an FRC robot and publishes the headset's tracking to robot code over NetworkTables 4. It is a fork of [QuestNav](https://github.com/QuestNav/QuestNav).

## What QuestX adds

- **Unfused measurements.** The headset publishes its VIO pose (120 Hz, local tracking frame) and field-relative AprilTag poses separately. Robot code fuses them with drivetrain odometry in one estimator.
- **Covariance.** Each AprilTag measurement carries a 6×6 pose covariance and a planar field covariance, computed from the tag corner geometry. QuestXLib turns it into standard deviations for WPILib's `addVisionMeasurement`.
- **NAPA detector.** The [NAPA](https://github.com/zwatx/NAPA) tag detector is the default; libapriltag remains selectable.
- **Native camera capture.** An NDK Camera2 client reads the passthrough camera directly, as an alternative to Meta's camera API.
- **VIO quality.** Environment-depth checks of VIO drift, published on `/QuestX/v2/vioQuality`.
- **Web dashboard.** Configuration, status, logs, AprilTag preview, a 3D view of the robot and field, and custom field layouts, served by the headset on port 5801.

## Repository layout

| Path | Contents |
| --- | --- |
| `unity/` | Headset app (Unity, C#). Sources are in `unity/Assets/QuestX/`. |
| `questx-lib/` | Robot-side Java library (QuestXLib). |
| `protos/` | Protobuf messages and the numeric array layouts (`measurement-v3.md`, `measurement-v4.md`). |
| `questx-web-ui/` | Web dashboard (Vue), bundled into the app. |
| `native/` | NAPA restore script (`napa/`) and the Camera2 capture plugin (`questx-camera/`). |
| `tests/` | Standalone .NET, Python, and on-headset checks. Most directories have a README. |
| `docs/` | Documentation site (Docusaurus). |

## Build and test

- Headset app, protobufs, and web UI: [Development Setup](docs/docs/2-development/1-development-setup.mdx). Restore NAPA first with `python native/napa/restore.py`.
- Robot code: [Robot Code Setup](docs/docs/1-getting-started/8-robot-code.mdx).
- Interfaces: [NetworkTables reference](docs/docs/3-api-reference/2-networktables.md) and [Web API](docs/docs/3-api-reference/1-web-api.md).
- Checks: `.github/workflows/localization-checks.yml` runs most `tests/` suites and the QuestXLib tests. The `tests/*/README.md` files give the local commands.
- Docs site: `cd docs && npm ci && npm run start`.

QuestX has no published releases yet. The vendordep URL in the docs points at `maven.questx.gg`, which is not live.

## License

Code derived from QuestNav is MIT licensed; see [LICENSE](LICENSE).

NAPA is not part of this repository. `native/napa/restore.py` downloads the published binaries at build time. NAPA is licensed GPL-3.0-only or under a commercial license; see [native/napa/README.md](native/napa/README.md) and the `napa-*.txt` files in `unity/Assets/StreamingAssets/`, which ship with the app.
