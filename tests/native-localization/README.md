# NT4 capture and native library checks

Tools for recording what a headset publishes over NetworkTables, checking those recordings
against the wire format, and smoke-testing the native libraries on a Quest.

| File | Purpose |
| --- | --- |
| `quest_nt_capture.py` | Records `/QuestX/v2/vio`, `/QuestX/v4/apriltag`, `/QuestX/v3/apriltag`, and the Limelight pose and stddev topics to a JSONL file. Read-only: it never publishes commands, resets, or configuration. |
| `verify_physical_capture.py` | Checks a capture file offline. Despite its name, it checks transport and format only, not accuracy. |
| `test_capture_tools.py` | Unit tests for the two scripts. Standard library only. |
| `test_nt_loopback.py` | Runs real NT4 capture sessions on localhost against synthetic fixtures. Skipped without `pyntcore`. |
| `apriltag_android_check.c`, `poselib_android_check.c`, `napa_android_check.c` | On-headset checks of the Android `.so` files, built with the NDK and run over `adb`. The header comment of `napa_android_check.c` has the build and run commands; the other two follow the same pattern and load the libraries from `/data/local/tmp/quest-test-lib*.so`. |

## CI

`.github/workflows/localization-checks.yml` (job `capture-checks`) runs `test_capture_tools.py`
and `test_nt_loopback.py` on Python 3.12 with `pyntcore==2026.2.2`. The capture script itself
and the Android checks need a headset and are not run in CI.

## Run the tests

From the repository root:

```sh
python3 -m pip install pyntcore==2026.2.2   # only needed for the loopback test
python3 -m unittest discover -s tests/native-localization -p test_capture_tools.py -v
python3 -m unittest discover -s tests/native-localization -p test_nt_loopback.py -v
```

Set `QUESTX_NT_SMOKE_OUTPUT=<dir>` to keep the loopback test's synthetic captures and reports.

## Capture from a headset

```sh
python3 tests/native-localization/quest_nt_capture.py --output capture.jsonl --duration 30
python3 tests/native-localization/verify_physical_capture.py capture.jsonl
```

By default the capture script runs a localhost NT4 server (`--listen 127.0.0.1`, `--port4 5810`)
with persistence disabled. To reach it over USB, run `adb reverse tcp:5810 tcp:5810` and set the
headset's debug IP override to `127.0.0.1`. To read from an existing server instead, pass
`--server <host>`. The default output is `work/napa/capture.jsonl`; existing files are never
overwritten. `--duration` is in seconds, at most 3600; Ctrl+C ends the capture cleanly.

The verifier follows [`protos/measurement-v4.md`](../../protos/measurement-v4.md) and the Java
decoder: exact array lengths, finite values, valid counts and ranges, a positive-definite 6×6
covariance, and a positive-definite planar covariance or six zeros. It fails if the capture has no
valid v4 or VIO sample. It also reports per-topic timing gaps, sequence gaps and repeats, tracking
epoch changes, and tracking loss.

A passing capture shows the data is well formed. It does not show the poses or covariances are
correct; that needs surveyed ground truth.
