# API Reference

These pages describe the interfaces between the QuestX headset app, robot code, and the web dashboard. If you are setting up a robot, start with the [Quick Start](/docs/getting-started/quick-start) instead.

## Interfaces

- **[NetworkTables](./2-networktables.md)**: every topic the headset publishes to the robot, the array layouts, and the command topic it reads.
- **[Web API](./1-web-api.md)**: the HTTP endpoints served on port 5801, used by the web dashboard.
- **Protocol Buffers**: the message definitions in [`protos/`](https://github.com/AadiJo/questx/tree/main/protos). The array layouts of the AprilTag topics are in [`protos/measurement-v3.md`](https://github.com/AadiJo/questx/blob/main/protos/measurement-v3.md) and [`protos/measurement-v4.md`](https://github.com/AadiJo/questx/blob/main/protos/measurement-v4.md).
- **Java library (QuestXLib)**: the robot-side library in [`questx-lib/`](https://github.com/AadiJo/questx/tree/main/questx-lib). Its Javadoc builds with the Gradle `javadoc` task once the protobuf classes are generated (see [Development Setup](/docs/development/development-setup)).
- **C# app**: the Unity sources in [`unity/Assets/QuestX/`](https://github.com/AadiJo/questx/tree/main/unity/Assets/QuestX).

QuestX does not host generated API documentation.
