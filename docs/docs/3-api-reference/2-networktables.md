---
title: NetworkTables
---

# NetworkTables Reference

The headset app is an NT4 client. It connects to the robot at the address derived from the team number (or the debug IP override) on port 5810. Application data is under `/QuestX`; camera metadata is under `/CameraPublisher/Passthrough`.

Every published pose is the **robot's** pose. The app measures the headset's center-eye pose and moves it to the robot origin with the robot-to-Quest transform set in the web interface (**3D view** > **Robot**). Robot code must not apply the mount again. Changing the transform starts a new VIO tracking epoch. The camera orientation setting only rotates images; it never changes a pose.

Source: topic paths are in [`QuestXConstants.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/Core/QuestXConstants.cs); values are written in [`NetworkTableConnection.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/Network/NetworkTableConnection.cs), [`MeasurementWireFormat.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/Network/MeasurementWireFormat.cs), [`MeasurementTelemetry.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/Network/MeasurementTelemetry.cs), [`LimelightTelemetry.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/Network/LimelightTelemetry.cs), and [`NtCameraSource.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/Network/NtCameraSource.cs).

## Measurement topics

Use these for fusion. Each value's NetworkTables timestamp is the capture time on the NT clock, so robot code can use it directly as the measurement time.

| Topic | Type | Rate | Contents |
| --- | --- | --- | --- |
| `/QuestX/v2/vio` | `double[14]` | 120 Hz | Unfused VIO robot pose in the headset's local tracking frame. |
| `/QuestX/v4/apriltag` | `double[]`, 53 + 2N | Per accepted solve | Field-relative AprilTag robot pose with quality metadata, the 6×6 pose covariance, and the planar field X/Y/heading covariance. |
| `/QuestX/v3/apriltag` | `double[]`, 26 + 2N | Per accepted solve | v4 without the covariance blocks. |
| `/QuestX/v2/apriltag` | `double[]`, 23 + N | Per accepted solve | v3 without ambiguity, reprojection error, latency, and per-tag ambiguity. |
| `/QuestX/v2/vioQuality` | `double[25]` | 15 Hz | VIO drift measured against environment depth, plus head tracking state. |
| `/QuestX/v2/vioMotion` | `double[8]` | 15 Hz | Peak head acceleration and angular speed over the last two report intervals. |
| `/QuestX/vioData` | protobuf `ProtobufQuestXVioData` | 120 Hz | Same sample as `/QuestX/v2/vio`. |
| `/QuestX/aprilTagData` | protobuf `ProtobufQuestXAprilTagData` | Per accepted solve | Same measurement as `/QuestX/v2/apriltag`. |

N is the number of contributing tags. All AprilTag topics are written together for each measurement and share a sequence ID. QuestXLib reads `/QuestX/v2/vio` and `/QuestX/v4/apriltag` by default; `MeasurementTransport` selects `V3`, `V2`, or `LEGACY_PROTOBUF` (the two protobuf topics) for older headset apps.

The VIO pose is **not field-aligned** and is not fused with AprilTags. The AprilTag pose is a single-frame solve and is **not fused with VIO**. Alignment, rejection, and fusion happen on the robot; see [Robot-Side Fusion](../4-apriltag-tracking/4-kalman-filter.md).

### Shared header

The numeric arrays start with the same five values. 64-bit integers are split into unsigned 32-bit words, which a double holds exactly.

| Index | Value |
| --- | --- |
| 0–1 | Sequence ID, low word then high word. Starts at 0 for each app process. |
| 2–3 | Capture time on the NT clock in microseconds, low word then high word. |
| 4 | Quest app uptime in seconds. Diagnostic only. |

### `/QuestX/v2/vio`

| Index | Value |
| --- | --- |
| 0–4 | Shared header. |
| 5–7 | Robot translation x, y, z in meters, relative to the current tracking origin, WPILib axes. |
| 8–11 | Robot rotation quaternion w, x, y, z. |
| 12 | Position tracked (1) or not (0). |
| 13 | Tracking epoch. |

The tracking epoch increments on a recenter or tracking-origin change, on a pose reset, and when the robot-to-Quest transform changes. Do not compute VIO deltas across an epoch change; re-establish the local-to-field alignment instead. While a recenter settles, the app repeats the last pre-recenter pose and reports it as not tracking.

### AprilTag arrays

The full layouts are in [`protos/measurement-v3.md`](https://github.com/AadiJo/questx/blob/main/protos/measurement-v3.md) and [`protos/measurement-v4.md`](https://github.com/AadiJo/questx/blob/main/protos/measurement-v4.md). Summary of v4:

| Index | Value |
| --- | --- |
| 0–4 | Shared header. Capture time is the camera exposure time. |
| 5–11 | Field-relative robot translation (m) and rotation quaternion w, x, y, z. |
| 12 | Contributing tag count N. |
| 13–14 | PoseLib inlier corner count and candidate corner count. |
| 15 | Inlier ratio. |
| 16 | Average camera-to-tag distance, meters. |
| 17–22 | Standard deviations: forward, left, up (m); roll, pitch, yaw (rad). |
| 23 | Measurement ambiguity, 0–1. |
| 24 | RMS reprojection error of the published pose, pixels. |
| 25 | Processing latency from capture to publication, milliseconds. |
| 26–46 | 6×6 pose covariance, upper triangle row by row. |
| 47–52 | Planar covariance xx, xy, x-heading, yy, y-heading, heading-heading. All zero when heading is undefined. |
| 53 … 52+N | Tag IDs. |
| 53+N … 52+2N | Per-tag ambiguity, same order as the IDs. |

v3 is indices 0–25 followed by the tag IDs and per-tag ambiguities. v2 is indices 0–22 followed by the tag IDs.

The covariance is computed on the Quest from the corner geometry (distance, viewing angle, tag count, and spread) and widened where a planar target's mirror solution also fits. The standard deviations are marginals of that covariance along the robot's axes. For WPILib's `addVisionMeasurement`, use `AprilTagFrame.pose2dStdDevs(predictedPoseAtCapture)`, which uses the planar covariance; check `hasPlanarCovariance()` first. Robot code remains responsible for rejecting bad measurements.

### `/QuestX/v2/vioQuality`

Each tick the app casts a 16 × 10 fan of environment-depth rays from the headset and matches the hits to a keyframe up to 1 s old. Static surfaces should stay put in the VIO frame, so any common shift of the matched surfaces is VIO error. Directions the visible surfaces cannot constrain (for example horizontal motion when only the floor is visible) report zero drift with a 2 m standard deviation.

| Index | Value |
| --- | --- |
| 0–4 | Shared header (own sequence). Capture time is when the rays were cast. |
| 5 | Status: 0 ok, 1 depth raycast not supported, 2 not ready, 3 not tracking or recenter settling, 4 too few depth hits, 5 new keyframe, 6 too few matches. |
| 6 | Tracking epoch, same counter as `/QuestX/v2/vio`. A new epoch starts a new keyframe. |
| 7–9 | Head position tracked, position valid, orientation tracked (0/1). |
| 10–11 | Head angular speed (rad/s) and linear speed (m/s). |
| 12 | Keyframe baseline, seconds (status 0 only). |
| 13–15 | Rays cast, usable hits, fraction of rays blocked closer than 0.3 m. |
| 16–17 | Matched hits and inlier ratio (status 0 only). |
| 18–20 | Drift x, y, z in meters since the keyframe, in the VIO frame with WPILib axes (status 0 only). |
| 21–23 | Drift standard deviation x, y, z, meters, minimum 1 cm (status 0 only). |
| 24 | Inlier point-to-plane residual RMS, meters (status 0 only). |

Check the status before using the drift. For any status other than 0, indices 18–24 are all zero, so a zero drift with a zero standard deviation means the app made no estimate.

Consecutive reports share a keyframe, so they are not independent. The estimator is checked with synthetic data in `tests/vio-quality`; it has not been measured against ground truth on a headset.

### `/QuestX/v2/vioMotion`

A hit or a hard launch can degrade VIO before the depth check sees it. Once per Unity frame the app reads the runtime's head linear and angular velocity. The runtime reports no acceleration under OpenXR, so acceleration is the size of the velocity change since the previous frame divided by the frame time. Frames less than 4 ms apart are skipped. No difference is taken across a frame where the headset is not tracking or a recenter is settling, because a recenter rotates the frame the velocities are expressed in.

This is a separate topic because robot readers check that `/QuestX/v2/vioQuality` has exactly 25 values. Both are published on the same tick.

| Index | Value |
| --- | --- |
| 0–4 | Shared header (own sequence). Capture time is when the report was built, at the end of its window. |
| 5 | Frames measured: velocity differences in the window. 0 means indices 6–7 were not measured (not tracking, or no new frame). |
| 6 | Peak head acceleration, m/s². This is the headset's own acceleration, which includes robot rotation acting at the mount's offset from the robot center. |
| 7 | Peak head angular speed, rad/s. |

The window is the last two report intervals, about 0.13 s, so a robot that reads only the latest value still sees a spike after missing one report. At a 120 Hz frame rate, index 5 reads about 16.

Treat high values as a reason to trust VIO displacement less around the report, for example by scaling the VIO noise with `1 + (acceleration / limit)²`. Neither the values nor a limit have been measured on a headset. Log the topic with the robot standing still to find the noise floor before choosing a limit.

## Status and command topics

| Topic | Type | Rate | Contents |
| --- | --- | --- | --- |
| `/QuestX/deviceData` | protobuf `ProtobufQuestXDeviceData` | 3 Hz | `battery_percent` (same value as `/QuestX/batteryPercent`) and `tracking_lost_counter` (tracked-to-untracked transitions since app start). |
| `/QuestX/batteryPercent` | `int` | 3 Hz | Battery percentage, 0–100, or -1 when the headset does not report a level. |
| `/QuestX/version` | `string` | Once at startup | The app's `Application.version`. |
| `/QuestX/webUrl` | `string` | On change, checked at 3 Hz | Web dashboard URL, for example `http://10.TE.AM.x:5801`. Empty while the headset has no IPv4 address. |
| `/QuestX/response` | protobuf `ProtobufQuestXCommandResponse` | Once per command | `command_id`, `success`, and `error_message` on failure. |
| `/QuestX/request` | protobuf `ProtobufQuestXCommand` | Robot to Quest | Commands from the robot. The only command is `POSE_RESET`. |

`POSE_RESET` rotates the VIO frame about the vertical axis and translates it so that the next VIO sample reports the target pose's position and yaw; roll and pitch stay measured. That sample starts a new tracking epoch. The reset is rejected while the headset is not tracking or a recenter is settling. QuestXLib sends it with `setPose()`.

The app also reads `/FMSInfo/IsRedAlliance`, which the Driver Station publishes, to color the robot in the web interface's 3D view.

## Diagnostic topics

These are independent topics written at different times. Do not combine them for fusion; use the atomic arrays above.

### `/QuestX/telemetry/vio/` and `/QuestX/telemetry/apriltag/`

Named snapshots of the latest measurement, written at about 10 Hz.

| Topic suffix | Both | Contents |
| --- | --- | --- |
| `xMeters`, `yMeters`, `zMeters`, `rollRadians`, `pitchRadians`, `yawRadians` | Yes | Latest robot pose. |
| `sequenceId`, `captureTimestampMicros`, `appTimestampSeconds` | Yes | Header of the latest measurement. |
| `ageMilliseconds` | Yes | Time since capture; -1 before the first measurement. |
| `hasMeasurement`, `publishCount` | Yes | Whether a measurement exists, and successful local writes of `/QuestX/v2/vio` or `/QuestX/v4/apriltag`. |
| `isTracking`, `trackingEpoch` | VIO only | Tracking flag and epoch. |
| `tagIds`, `tagAmbiguities`, `tagCount`, `inlierCount`, `cornerCount`, `inlierRatio`, `averageTagDistanceMeters` | AprilTag only | Tag and solve quality values. |
| `stdDevXMeters`, `stdDevYMeters`, `stdDevZMeters`, `stdDevRollRadians`, `stdDevPitchRadians`, `stdDevYawRadians` | AprilTag only | Standard deviations. |
| `ambiguity`, `reprojectionErrorPixels`, `processingLatencyMilliseconds` | AprilTag only | Same as v3 indices 23–25. |

### `/QuestX/limelight/`

A Limelight-style view of the latest AprilTag measurement, for dashboards and code written against `LimelightHelpers`.

| Topic suffix | Contents |
| --- | --- |
| `botpose_wpiblue` | Robot pose x, y, z (m), roll, pitch, yaw (deg), latency (ms), tag count, tag span (always 0), average distance (m), average area (%), then 7 values per tag. |
| `headsetpose_wpiblue` | Same layout for the headset center-eye pose. |
| `rawfiducials` | Per tag: ID, tx, ty, area, camera distance, headset distance, ambiguity. |
| `stddevs` | x, y, z (m), roll, pitch, yaw (deg). |
| `tagIds` | IDs in the latest measurement. |
| `latencyMilliseconds` | Capture-to-publication latency of the latest measurement. |
| `tv`, `tid` | 1 and the first tag's ID when the latest measurement is at most 250 ms old; otherwise 0 and -1. |
| `ageMilliseconds`, `hb` | Age of the latest measurement and a heartbeat counter, about 10 Hz. |
| `detectedIds` | IDs the detector saw in its latest frame, 3 Hz. |
| `status`, `reason` | Latest pipeline outcome and its reason, 3 Hz. |
| `fieldLayout`, `layoutLoaded`, `layoutTagCount` | Loaded field layout file, whether it loaded, and its tag count, 3 Hz. |
| `poseReference` | A string describing the pose frames. |

Like Limelight, `botpose_wpiblue`, `headsetpose_wpiblue`, and `rawfiducials` carry the publication time as their NetworkTables timestamp. Subtract the latency once to get the capture time. The latency is index 6 of the two pose arrays. `rawfiducials` has no latency value, so use `latencyMilliseconds` for it. The measurement topics above carry the capture time instead.

## Camera topics

These follow WPILib's CameraServer layout for the source named `Passthrough`.

| Topic | Type | Contents |
| --- | --- | --- |
| `/CameraPublisher/Passthrough/source` | `string` | Always `unknown:`. |
| `/CameraPublisher/Passthrough/streams` | `string[]` | `["mjpg:http://<quest-ip>:5801/video"]`, or empty while the headset has no IPv4 address. |
| `/CameraPublisher/Passthrough/description` | `string` | `Quest Headset Camera`. |
| `/CameraPublisher/Passthrough/connected` | `boolean` | Whether the passthrough stream is running. |
| `/CameraPublisher/Passthrough/mode` | `string` | Selected mode, for example `640x360 MJPEG 24 fps`. |
| `/CameraPublisher/Passthrough/modes` | `string[]` | Every supported resolution crossed with 1, 5, 15, 24, 30, 48, and 60 fps. |

`mode` and `modes` give the camera's capture resolution. With the Left or Right camera orientation, the streamed frames are rotated, so their width and height are swapped.

## Unused topics

`/QuestX/frameData` (legacy fused pose) and `/QuestX/streams` have publishers but are never written. Use `/QuestX/v2/vio` and `/CameraPublisher/Passthrough/streams`.
