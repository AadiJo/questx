---
title: Web API
---

# Web API

The headset serves the web dashboard and a JSON API on port 5801: `http://<quest-ip>:5801/`. The routes are in [`ConfigServer.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/WebServer/Server/ConfigServer.cs) and the request and response models in [`ConfigModel.cs`](https://github.com/AadiJo/questx/blob/main/unity/Assets/QuestX/WebServer/Models/ConfigModel.cs).

- `/api/*` returns JSON unless noted.
- Responses include `Access-Control-Allow-Origin: *`. `OPTIONS` on any `/api` path returns 200.
- An unknown `/api` route returns 404 with `{ "success": false, "message": "Not found" }`.
- An unhandled error returns 500 with `{ "success": false, "message": "<error>" }`.
- Errors use the `SimpleResponse` shape: `{ "success": boolean, "message": string }`.
- Other paths serve the dashboard's static files.

## Endpoints

| Method and path | Purpose |
| --- | --- |
| `GET /api/config` | Read the configuration. |
| `POST /api/config` | Change one or more configuration values. |
| `POST /api/reset-config` | Reset the configuration to defaults. |
| `GET /api/download-database` | Download the SQLite configuration database. |
| `POST /api/upload-database` | Replace the configuration database. |
| `GET /api/info` | App and device information. |
| `GET /api/status` | Live tracking, battery, network, and AprilTag pipeline status. |
| `GET /api/logs` | Recent app log entries. |
| `DELETE /api/logs` | Clear the collected logs. |
| `POST /api/restart` | Restart the app. |
| `POST /api/reset-pose` | Reset the VIO pose to the origin. |
| `GET /api/video-modes` | Modes available to the passthrough stream. |
| `GET /api/apriltag-video-modes` | Modes available to the AprilTag detector. |
| `GET /api/apriltag-frame` | Latest AprilTag preview frame with detected corners. |
| `GET /api/scene` | Poses and detections drawn by the dashboard's 3D view. |
| `GET /api/scene/layout` | The field layout loaded at startup. |
| `GET /api/apriltag-field-layouts` | List bundled and custom field layouts. |
| `POST /api/apriltag-field-layouts` | Create or replace a custom field layout. |
| `GET /api/apriltag-field-layouts/{name}` | Read a custom field layout. |
| `PATCH /api/apriltag-field-layouts/{name}` | Rename a custom field layout. |
| `DELETE /api/apriltag-field-layouts/{name}` | Delete a custom field layout. |
| `GET /video` | MJPEG passthrough stream. |

## Configuration

### `GET /api/config`

Default values:

```json
{
  "success": true,
  "teamNumber": 9999,
  "debugIpOverride": "",
  "allowedPoseResetTimeoutMs": 120,
  "enableAutoStartOnBoot": true,
  "enablePassthroughStream": false,
  "enableHighQualityStream": false,
  "cameraOrientation": 0,
  "previewScale": 4,
  "robotToQuest": { "x": 0.0, "y": 0.0, "z": 0.0, "roll": 0.0, "pitch": 0.0, "yaw": 0.0 },
  "streamMode": { "width": 320, "height": 240, "framerate": 24, "quality": 75 },
  "enableAprilTagDetector": true,
  "aprilTagDetectorMode": {
    "mode": 0,
    "width": 1280,
    "height": 1280,
    "framerate": 30,
    "ignoredIds": [],
    "maxDistance": 4.0,
    "minimumNumberOfTags": 1,
    "fieldLayoutFile": "2026-rebuilt-welded.json",
    "detector": 0
  },
  "enableDebugLogging": false,
  "timestamp": 1765759907
}
```

| Field | Meaning |
| --- | --- |
| `teamNumber` | FRC team number. The app connects to the robot at `10.TE.AM.2`. |
| `debugIpOverride` | NetworkTables server address that replaces the team-number address. Empty when unused. |
| `allowedPoseResetTimeoutMs` | Maximum age of a robot pose-reset command, in milliseconds. |
| `enableAutoStartOnBoot` | Start the app when the headset boots. |
| `enablePassthroughStream` | Run the MJPEG passthrough stream. |
| `enableHighQualityStream` | Allow stream modes larger than 640×480. |
| `cameraOrientation` | How the headset is rolled on the robot: 0 normal, 1 upside-down, 2 left, 3 right. Rotates images only; poses are unaffected. |
| `previewScale` | AprilTag preview downscale per side: 1, 2, 4, or 8. |
| `robotToQuest` | Headset center-eye pose in the robot frame: meters and degrees, WPILib axes. Translations are limited to ±2 m, angles to ±180°. |
| `streamMode` | Passthrough stream resolution, frame rate, and JPEG quality (1–100). |
| `enableAprilTagDetector` | Run the AprilTag detector. |
| `aprilTagDetectorMode.mode` | Detection mode. Always send 0 (traditional), the only implemented mode. The server does not check this value. |
| `aprilTagDetectorMode.width`, `height`, `framerate` | Detector camera mode. Must be one of `GET /api/apriltag-video-modes`. |
| `aprilTagDetectorMode.ignoredIds` | Tag IDs dropped before solving. |
| `aprilTagDetectorMode.maxDistance` | Maximum tag distance in meters. |
| `aprilTagDetectorMode.minimumNumberOfTags` | Tags required for a measurement: 1, 2, 3, or 4. |
| `aprilTagDetectorMode.fieldLayoutFile` | Field layout to load. Takes effect on the next app restart. |
| `aprilTagDetectorMode.detector` | Detector backend: 0 NAPA, 1 libapriltag. Takes effect on the next frame. |
| `enableDebugLogging` | Verbose logging: NetworkTables messages below warning level and every AprilTag measurement. |
| `timestamp` | Server time, Unix seconds. |

### `POST /api/config`

Send any subset of the fields above. Omitted fields are unchanged. `aprilTagDetectorMode` replaces the whole detector mode, so send all of its fields; `fieldLayoutFile` and `detector` inside it may be omitted to keep their current values.

```sh
curl -X POST http://<quest-ip>:5801/api/config \
  -H "Content-Type: application/json" \
  -d '{"teamNumber": 1234, "enablePassthroughStream": true}'
```

The server checks and saves fields one at a time, so a request is not all-or-nothing. An invalid value returns 400 with a message naming the problem, for example an unsupported camera orientation or preview scale, an out-of-range `robotToQuest`, an unsupported detector camera mode or tag count, or an unknown field layout. Fields the server handled before the invalid one stay saved. Inside `aprilTagDetectorMode`, an unknown `fieldLayoutFile` or an out-of-range `detector` returns 400 after the rest of the detector mode is saved. After a 400, read the configuration back with `GET /api/config`. Success returns `{ "success": true, "message": "Configuration updated" }`.

### `POST /api/reset-config`

Resets every value to its default. Returns `{ "success": true, "message": "Configuration reset to defaults" }`.

### `GET /api/download-database` and `POST /api/upload-database`

Download returns the SQLite database as `application/octet-stream` (`config.db`), or 404 if it does not exist. Upload takes the raw file as the request body, returns 400 if the body is empty, and applies on the next app restart.

## Status and control

### `GET /api/info`

`appName`, `version`, `unityVersion`, `buildDate`, `platform`, `deviceModel`, `operatingSystem`, `connectedClients`, `serverPort`, and `timestamp`.

### `GET /api/status`

| Field | Meaning |
| --- | --- |
| `position`, `rotation`, `eulerAngles` | Headset VIO pose in WPILib axes. `rotation` is a quaternion. |
| `isTracking`, `trackingLostEvents`, `trackingEpoch` | Tracking state, tracked-to-untracked transitions since start, and VIO epoch. |
| `batteryPercent`, `batteryLevel`, `batteryStatus`, `batteryCharging` | Battery state. |
| `networkConnected`, `ipAddress`, `teamNumber`, `robotIpAddress` | NetworkTables connection and addresses. |
| `fps`, `frameCount`, `vioPublishCount` | App frame rate, Unity frame count, and VIO samples published. |
| `aprilTag` | Detector state and counters: field layout and whether it loaded, detected IDs, camera frames and failures, solves, measurements and publishes, the latest measurement's tags, inliers, distance and standard deviation, the last outcome and reason, the active detector and capture backend, average stage timings, and frame rates. |
| `passthroughStream` | Capture failures, last frame age, and connected stream clients. |
| `connectedClients` | Web clients seen recently. |
| `passthroughResolutionLockedByAprilTag`, `effectivePassthroughResolution` | Whether the detector has set the camera resolution, and the resolution in use. |
| `timestamp` | Server time, Unix seconds. |

### `GET /api/logs` and `DELETE /api/logs`

`GET` returns `{ "success": true, "logs": [...] }` with the most recent entries, oldest first. The optional `count` query parameter sets the maximum (default 100). Each entry has `Message`, `StackTrace`, `Type` (`Log`, `Warning`, `Error`, `Assert`, or `Exception`), and `Timestamp` in Unix milliseconds. `DELETE` clears the log buffer.

### `POST /api/restart`

Responds, then restarts the app.

### `POST /api/reset-pose`

Runs the same pose reset as the robot's `POSE_RESET` command, with the robot at the field origin facing +X. The VIO frame is re-based and a new tracking epoch starts. Returns `{ "success": true, "message": "Pose reset initiated" }` before the reset runs.

## Camera

### `GET /api/video-modes`

Returns an array of `{ "width", "height", "framerate" }` for the passthrough stream. Returns 503 if the stream is not initialized.

### `GET /api/apriltag-video-modes`

Returns the same shape for the AprilTag detector: every supported camera resolution crossed with the supported frame rates. The high-quality stream setting does not limit this list.

### `GET /api/apriltag-frame?after=<frameId>`

Long-polls for the next AprilTag preview frame. The server waits up to one second for a frame whose ID differs from `after` (default -1), then responds with `application/octet-stream`:

1. a 4-byte little-endian length,
2. that many bytes of UTF-8 JSON: `version`, `enabled`, `streamEnabled`, `frameId`, `width`, `height`, `ageMs`, `waitMs`, `maxAgeMs`, and `tags` (each with `id` and four `corners`),
3. the JPEG image.

A heartbeat with no new frame has no JPEG and `width` and `height` of 0. Frames older than 2 s are not sent. An invalid `after` returns 400.

### `GET /video`

MJPEG stream (`multipart/x-mixed-replace`) of the passthrough camera. This is the URL published in `/CameraPublisher/Passthrough/streams`.

## Scene

### `GET /api/scene`

The data behind the dashboard's 3D view. Poses are `{ x, y, z, qw, qx, qy, qz }` in meters, WPILib axes.

| Field | Meaning |
| --- | --- |
| `alliance` | `"red"`, `"blue"`, or `null` from `/FMSInfo/IsRedAlliance`. |
| `robotToQuest` | The configured mount. |
| `vio` | Latest VIO sample: `tracking`, `epoch`, `ageMs`, `robotPose`, `headsetPose`. `null` before the first sample. |
| `field.estimate` | The dashboard's VIO-to-field alignment estimate, used only for display. |
| `field.lastCorrection` | Size of the last alignment correction: `meters`, `yawRadians`, `intervalSeconds`. |
| `field.measurement` | Latest AprilTag measurement: `ageMs`, `robotPose`, `headsetPose`, `tagIds`, `ambiguity`, `reprojectionErrorPixels`, `averageTagDistanceMeters`, `stdDevs`. |
| `detections` | Latest detector frame if under 2 s old: image size, intrinsics, `headsetToCamera`, and per-tag `id`, `status`, `cameraToTag`, `ambiguity`, `reprojectionErrorPixels`. |
| `detector` | `active`, `lastOutcome`, `lastReason`. |

### `GET /api/scene/layout`

The field layout loaded at startup: `file`, `loaded`, `tagSize`, `field` (`length`, `width`), and `tags` (each `id` and `pose`). It can differ from the selected `fieldLayoutFile` until the app restarts.

## Field layouts

Bundled layouts ship in the APK and are read-only. Custom layouts are stored on the headset in `apriltag/fieldlayouts-custom` under the app's persistent data directory. A custom name cannot match a bundled name.

### `GET /api/apriltag-field-layouts`

```json
[
  { "fileName": "2026-rebuilt-welded.json", "displayName": "2026 rebuilt welded", "source": "bundled", "tagCount": 32 },
  { "fileName": "practice.json", "displayName": "practice", "source": "custom", "tagCount": 8 }
]
```

### `POST /api/apriltag-field-layouts`

Creates or replaces a custom layout. Body: `{ "name": "practice", "content": "<layout JSON as a string>" }`. The name may omit `.json` and must match `[A-Za-z0-9._-]{1,64}`. The content must be a WPILib field layout with at least one tag, a `pose` on every tag, finite translations, and no duplicate IDs. Returns `{ "success": true, "fileName": "practice.json", "tagCount": 8 }`, 400 for an invalid name or layout, or 413 for a body over 10 MB.

### `GET /api/apriltag-field-layouts/{name}`

Returns a custom layout's JSON. Bundled layouts return 403; a missing layout returns 404.

### `PATCH /api/apriltag-field-layouts/{name}`

Renames a custom layout. Body: `{ "newName": "..." }`. If the layout was selected, the selection follows it. Returns `{ "success": true, "oldFileName", "newFileName", "reselectedConfigPointer" }`; 403 for a bundled layout, 404 if missing, 409 if the new name exists.

### `DELETE /api/apriltag-field-layouts/{name}`

Deletes a custom layout. If it was selected, the selection falls back to the default bundled layout. Returns `{ "success": true, "deletedFileName", "fellBackTo" }` (`fellBackTo` is `null` when the selection did not change); 403 for a bundled layout, 404 if missing.
