---
title: About QuestX
---

# About QuestX

QuestX runs on a Meta Quest headset mounted on an FRC robot and sends the headset's tracking to robot code over NetworkTables 4 (NT4). It is a fork of [QuestNav](https://github.com/QuestNav/QuestNav).

The headset publishes two measurements and does not fuse them:

- **VIO**: the headset's visual-inertial odometry pose at 120 Hz, in the headset's local tracking frame.
- **AprilTag**: a field-relative pose solved from the AprilTags in the passthrough camera image, with a covariance for each measurement.

Robot code fuses both with drivetrain odometry in its own pose estimator. See [AprilTag Tracking](../4-apriltag-tracking/1-apriltag-overview.md).

## Why a Quest

- Several tracking cameras and an IMU feed the headset's VIO
- Up to 120 Hz pose updates
- Lower cost than most FRC vision coprocessors
- [Qualcomm XR2 Gen 2](https://www.qualcomm.com/products/mobile/snapdragon/xr-vr-ar/snapdragon-xr2-gen-2-platform) processor with 8 GB RAM and dedicated video hardware
- Built-in rechargeable battery

:::tip
The Quest 3S is recommended for FRC because it costs less. The Quest 3's depth projector does not help robot navigation.
:::

## How It Works

1. The headset's tracking cameras and IMU produce a VIO pose.
2. The passthrough camera feeds the AprilTag detector (NAPA by default, or libapriltag), and PoseLib solves the camera pose from the tag corners and the field layout.
3. Both poses are moved from the headset to the robot origin with the robot-to-Quest mount set in the web interface.
4. The headset publishes them over a wired Ethernet connection to NetworkTables.
5. QuestXLib on the robot reads them; robot code aligns, rejects, and fuses them.

## Robot Commands and Configuration

- The robot can send one command, `POSE_RESET`, which re-bases the VIO frame on a given pose (`QuestX.setPose()` in QuestXLib).
- Configuration (team number, camera modes, detector settings, field layout, robot-to-Quest mount) is set in the web interface on port 5801. See the [Web API](../3-api-reference/1-web-api.md).
- Every topic the headset publishes is listed in the [NetworkTables reference](../3-api-reference/2-networktables.md).

## Demo Video

This demo video shows QuestNav, the project QuestX is based on:

<iframe width="560" height="315" src="https://www.youtube.com/embed/Mo0p1GGeasM?si=pigvJwCiWEIoZxlO" title="YouTube video player" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerpolicy="strict-origin-when-cross-origin" allowfullscreen></iframe>

For a more comprehensive demonstration, view the [full video on YouTube](https://youtu.be/Mo0p1GGeasM).

## Thanks

QuestX builds on QuestNav and the work of its contributors:

<a href="https://github.com/QuestNav/QuestNav/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=QuestNav/QuestNav" alt="QuestNav contributors" />
</a>

## Support

Report QuestX problems in the [QuestX issue tracker](https://github.com/AadiJo/questx/issues). For general Quest-on-a-robot questions, the [QuestNav Discord](https://discord.gg/CsRjKfn8Xa) is the community channel.

## Next Steps

Follow the [Quick Start](./quick-start) guide.