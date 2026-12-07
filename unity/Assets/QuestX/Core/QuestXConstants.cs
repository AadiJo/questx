using QuestX.Native.NTCore;

namespace QuestX.Core
{
    /// <summary>
    /// Contains all constants used by the QuestX application.
    /// These are constants meant NOT to change by the user or during runtime.
    /// </summary>
    public static class QuestXConstants
    {
        /// <summary>
        /// Constants related to network configuration and communication.
        /// </summary>
        public static class Network
        {
            /// <summary>
            /// Default NetworkTables publisher/subscriber options
            /// </summary>
            public static PubSubOptions NtPublisherSettings = PubSubOptions.AllDefault;

            /// <summary>
            /// NetworkTables server port
            /// </summary>
            public const int NT_SERVER_PORT = 5810;

            /// <summary>
            /// Default team number when none is provided
            /// </summary>
            public const int DEFAULT_TEAM_NUMBER = 9999;

            /// <summary>
            /// Team number to be set when IP override is being used
            /// </summary>
            public const int TEAM_NUMBER_DISABLED = -1;

            /// <summary>
            /// Minimum team number allowed to be set
            /// </summary>
            public const int MIN_TEAM_NUMBER = 1;

            /// <summary>
            /// Maximum team number allowed to be set
            /// </summary>
            public const int MAX_TEAM_NUMBER = 25599;
        }

        /// <summary>
        /// Constants related to NetworkTables topics and paths.
        /// </summary>
        public static class Topics
        {
            /// <summary>
            /// Base path for all QuestX topics
            /// </summary>
            public const string NT_BASE_PATH = "/QuestX";

            /// <summary>
            /// Base path for all QuestX topics
            /// </summary>
            public const string CAMERA_PUBLISHER = "/CameraPublisher";

            /// <summary>
            /// Command response topic (Quest to robot)
            /// </summary>
            public const string COMMAND_RESPONSE = NT_BASE_PATH + "/response";

            /// <summary>
            /// Command request topic (robot to Quest)
            /// </summary>
            public const string COMMAND_REQUEST = NT_BASE_PATH + "/request";

            /// <summary>
            /// Frame data topic
            /// </summary>
            public const string FRAME_DATA = NT_BASE_PATH + "/frameData";

            /// <summary>
            /// Unfused, local-frame Quest VIO measurements
            /// </summary>
            public const string VIO_DATA = NT_BASE_PATH + "/vioData";

            /// <summary>
            /// Field-relative AprilTag pose measurements and quality metadata
            /// </summary>
            public const string APRIL_TAG_DATA = NT_BASE_PATH + "/aprilTagData";

            public const string VIO_DATA_V2 = NT_BASE_PATH + "/v2/vio";

            /// <summary>
            /// VIO quality from environment depth (separate topic so /v2/vio decoders keep their fixed length)
            /// </summary>
            public const string VIO_QUALITY_V2 = NT_BASE_PATH + "/v2/vioQuality";

            /// <summary>
            /// Peak head acceleration and angular speed (separate topic so /v2/vioQuality readers keep their fixed length)
            /// </summary>
            public const string VIO_MOTION_V2 = NT_BASE_PATH + "/v2/vioMotion";
            public const string APRIL_TAG_DATA_V2 = NT_BASE_PATH + "/v2/apriltag";

            /// <summary>
            /// v2 AprilTag fields plus pose ambiguity and reprojection error
            /// </summary>
            public const string APRIL_TAG_DATA_V3 = NT_BASE_PATH + "/v3/apriltag";

            /// <summary>
            /// v3 AprilTag fields plus the published pose's 6x6 covariance
            /// </summary>
            public const string APRIL_TAG_DATA_V4 = NT_BASE_PATH + "/v4/apriltag";
            public const string VIO_TELEMETRY = NT_BASE_PATH + "/telemetry/vio/";
            public const string APRIL_TAG_TELEMETRY = NT_BASE_PATH + "/telemetry/apriltag/";

            /// <summary>
            /// Device data topic
            /// </summary>
            public const string DEVICE_DATA = NT_BASE_PATH + "/deviceData";

            /// <summary>
            /// Human-readable headset battery percentage
            /// </summary>
            public const string BATTERY_PERCENT = NT_BASE_PATH + "/batteryPercent";

            /// <summary>
            /// Video streams topic
            /// </summary>
            public const string VIDEO_STREAMS = NT_BASE_PATH + "/streams";

            /// <summary>
            /// QuestX version topic
            /// </summary>
            public const string VERSION = NT_BASE_PATH + "/version";

            /// <summary>
            /// Web dashboard URL topic, e.g. http://10.TE.AM.x:5801
            /// </summary>
            public const string WEB_URL = NT_BASE_PATH + "/webUrl";
        }

        /// <summary>
        /// Constants related to the display and update frequency.
        /// </summary>
        public static class Display
        {
            /// <summary>
            /// Quest display frequency (in Hz)
            /// </summary>
            public const float DISPLAY_FREQUENCY = 120.0f;
        }

        /// <summary>
        /// Constants related to FRC field dimensions and pose resets.
        /// </summary>
        public static class Field
        {
            /// <summary>
            /// FRC field length in meters
            /// </summary>
            public const float FIELD_LENGTH = 16.54f;

            /// <summary>
            /// FRC field width in meters
            /// </summary>
            public const float FIELD_WIDTH = 8.02f;
        }

        /// <summary>
        /// Constants related to logging
        /// </summary>
        public static class Logging
        {
            /// <summary>
            /// NetworkTables logging levels constants
            /// </summary>
            public static class NtLogLevel
            {
                /// <summary>Critical level logging</summary>
                internal const int CRITICAL = 50;

                /// <summary>Error level logging</summary>
                internal const int ERROR = 40;

                /// <summary>Warning level logging</summary>
                internal const int WARNING = 30;

                /// <summary>Info level logging</summary>
                internal const int INFO = 20;

                /// <summary>Debug level logging</summary>
                internal const int DEBUG = 10;

                /// <summary>Debug1 level logging</summary>
                internal const int DEBUG1 = 9;

                /// <summary>Debug2 level logging</summary>
                internal const int DEBUG2 = 8;

                /// <summary>Debug3 level logging</summary>
                internal const int DEBUG3 = 7;

                /// <summary>Debug4 level logging</summary>
                internal const int DEBUG4 = 6;
            }

            /// <summary>
            /// The lowest level to log when using DEBUG logging. Usually this is INFO, or DEBUG1
            /// </summary>
            public const int NT_LOG_LEVEL_MIN_DEBUG = NtLogLevel.DEBUG1;

            /// <summary>
            /// The lowest level to log when using STANDARD logging. Usually this is WARNING
            /// </summary>
            public const int NT_LOG_LEVEL_MIN_STANDARD = NtLogLevel.WARNING;

            /// <summary>
            /// The highest level to log. Almost ALWAYS this is CRITICAL.
            /// </summary>
            public const int NT_LOG_LEVEL_MAX = NtLogLevel.CRITICAL;

            /// <summary>
            /// Maximum number of logs to keep in memory
            /// </summary>
            public const int MAX_LOGS = 500;
        }

        /// <summary>
        /// Constants related to non-main loop timing
        /// </summary>
        public static class Timing
        {
            /// <summary>
            /// The rate to run the "SlowUpdate" loop at
            /// </summary>
            public const int SLOW_UPDATE_HZ = 3;

            /// <summary>
            /// The rate to run the "MainUpdate" loop at
            /// </summary>
            public const int MAIN_UPDATE_HZ = 120;

            /// <summary>
            /// How long VIO is held after a recenter is announced, in seconds. The runtime moves
            /// the tracking origin at a later frame than the announcement; during this window VIO
            /// repeats the last pre-recenter pose, marked not tracking, in its own epoch.
            /// </summary>
            public const double RECENTER_SETTLE_SECONDS = 0.1;
        }

        /// <summary>
        /// VIO quality monitor: environment-depth raycasts compared against a keyframe to measure VIO drift.
        /// </summary>
        public static class VioQuality
        {
            /// <summary>Master switch. When false only tracking state is published.</summary>
            public const bool ENABLED = true;

            /// <summary>Analysis rate. Each tick casts RAY_COLUMNS x RAY_ROWS rays and compares with the keyframe.</summary>
            public const int UPDATE_HZ = 15;

            public const int RAY_COLUMNS = 16;
            public const int RAY_ROWS = 10;

            /// <summary>Half horizontal spread of the ray fan around the headset forward direction (degrees).</summary>
            public const float RAY_HALF_YAW_DEG = 45f;

            /// <summary>Vertical spread of the ray fan; negative looks down (degrees).</summary>
            public const float RAY_PITCH_MIN_DEG = -35f;
            public const float RAY_PITCH_MAX_DEG = 20f;

            /// <summary>Hits closer than this count as near-field occlusion and are not used (m).</summary>
            public const float MIN_RANGE_METERS = 0.3f;

            /// <summary>Raycast maximum distance; depth beyond this is too noisy to help (m).</summary>
            public const float MAX_RANGE_METERS = 5f;

            public const float MIN_NORMAL_CONFIDENCE = 0.5f;
        }

        /// <summary>
        /// Constants for the web server configuration
        /// </summary>
        public static class WebServer
        {
            /// <summary>
            /// The port the web server listens on
            /// </summary>
            public const int SERVER_PORT = 5801;

            /// <summary>
            /// Whether to enable CORS headers for development mode
            /// </summary>
            public const bool ENABLE_CORS_DEV_MODE = true;
        }

        /// <summary>
        /// Constants for the mDNS responder that makes the headset reachable as quest.local
        /// </summary>
        public static class Mdns
        {
            /// <summary>
            /// Hostname without the .local suffix. Answered as quest.local and quest-TEAM.local
            /// </summary>
            public const string HOSTNAME = "quest";

            /// <summary>
            /// Standard mDNS port
            /// </summary>
            public const int PORT = 5353;

            /// <summary>
            /// Standard mDNS IPv4 multicast group
            /// </summary>
            public const string MULTICAST_ADDRESS = "224.0.0.251";

            /// <summary>
            /// Record TTL for multicast responses (RFC 6762 recommends 120s for host records)
            /// </summary>
            public const uint TTL_SECONDS = 120;

            /// <summary>
            /// Record TTL for legacy unicast responses (RFC 6762 caps these at 10s)
            /// </summary>
            public const uint LEGACY_UNICAST_TTL_SECONDS = 10;
        }

        /// <summary>
        /// Constants for the Tagalong UI behavior
        /// </summary>
        public static class TagalongUI
        {
            /// <summary>
            /// The distance the UI should follow the user at (in meters).
            /// </summary>
            public const float FOLLOW_DISTANCE = 2.0f;

            /// <summary>
            /// How quickly the UI moves towards the target position.
            /// </summary>
            public const float POSITION_SPEED = 4.0f;

            /// <summary>
            /// How quickly the UI rotates to match the user's rotation.
            /// </summary>
            public const float ROTATION_SPEED = 4.0f;

            /// <summary>
            /// Distance threshold for UI movement along the World X-axis (sideways).
            /// </summary>
            public const float POSITION_THRESHOLD_X = 0.5f;

            /// <summary>
            /// Distance threshold for UI movement along the World Y-axis (up/down).
            /// </summary>
            public const float POSITION_THRESHOLD_Y = 0.3f;

            /// <summary>
            /// The difference in angle at which the UI starts rotating.
            /// </summary>
            public const float ANGLE_THRESHOLD = 0.1f;
        }

        /// <summary>
        /// Constants for the AprilTag detector / field layout discovery.
        /// </summary>
        public static class AprilTag
        {
            /// <summary>
            /// 2025/2026 FRC field-tag black-square edge length, in meters.
            /// </summary>
            public const double TAG_SIZE_METERS = 0.1651;

            /// <summary>
            /// Maximum accepted age of the hardware exposure timestamp. This prevents a
            /// wall-clock adjustment or invalid SDK timestamp from placing a measurement
            /// outside the robot estimator's practical history window.
            /// </summary>
            public const double MAX_CAMERA_EXPOSURE_AGE_SECONDS = 5.0;

            /// <summary>
            /// Smallest black-square side, in pixels, that the Napa detector guarantees to find.
            /// Napa samples every <c>NAPA_MIN_TAG_PIXELS * 3 / 32</c> pixels, so 24 keeps a 2 px
            /// stride; 20 or less drops to full-resolution sampling and costs several times more.
            /// A 0.1651 m tag at the 4 m default max distance spans roughly 30+ px at 1280 wide.
            /// </summary>
            public const int NAPA_MIN_TAG_PIXELS = 24;

            /// <summary>
            /// Payload bits Napa may correct (tag36h11 allows 3). Napa accepts a third bit only
            /// when the wrong cells touch, as real damage does, and unknown IDs are still dropped
            /// against the field layout before solving.
            /// </summary>
            public const int NAPA_MAX_HAMMING = 3;

            /// <summary>
            /// Bundled field-layout JSON files that ship inside the APK under
            /// <c>StreamingAssets/apriltag/fieldlayouts/</c>. Hardcoded here because
            /// Android's <c>UnityWebRequest</c> path to streaming assets does not allow
            /// directory enumeration; this list is the authoritative source for the
            /// <c>/api/apriltag-field-layouts</c> endpoint.
            ///
            /// Add a new entry here whenever a new field layout JSON is added to the
            /// StreamingAssets directory.
            /// </summary>
            public static readonly string[] BUNDLED_FIELD_LAYOUTS =
            {
                "2026-rebuilt-welded.json",
                "2025-reefscape-welded.json",
            };

            /// <summary>
            /// Default field layout used when the user has not chosen one and on hard
            /// recovery from a missing custom file. Must appear in
            /// <see cref="BUNDLED_FIELD_LAYOUTS"/>.
            /// </summary>
            public const string DEFAULT_FIELD_LAYOUT_FILE = "2026-rebuilt-welded.json";

            /// <summary>
            /// Allowed values for the "Minimum Tags Required" dropdown. The estimator
            /// already rejects pose updates with fewer than this many kept tags; the
            /// list is constrained to plausible single-frame tag counts on the Quest
            /// passthrough camera (the camera FOV makes 5+ tags vanishingly rare).
            /// </summary>
            public static readonly int[] MINIMUM_TAGS_OPTIONS = { 1, 2, 3, 4 };
        }

        /// <summary>
        /// Constants for video streaming
        /// </summary>
        public static class VideoStream
        {
            /// <summary>
            /// Default max stream width when high-quality streams are disabled
            /// </summary>
            public const int DEFAULT_LOW_QUAL_STREAM_WIDTH = 640;

            /// <summary>
            /// Default max stream height when high-quality streams are disabled
            /// </summary>
            public const int DEFAULT_LOW_QUAL_STREAM_HEIGHT = 480;

            /// <summary>
            /// The maximum stream pixelcount (width * height) allowed when high-quality streams are disabled
            /// </summary>
            public const int MAX_LOW_QUAL_STREAM_PIXEL_COUNT =
                DEFAULT_LOW_QUAL_STREAM_HEIGHT * DEFAULT_LOW_QUAL_STREAM_WIDTH;

            /// <summary>
            /// The maximum framerate allowed when high-quality streams are disabled
            /// </summary>
            public const int MAX_LOW_QUAL_FRAMERATE = 30;

            /// <summary>
            /// Framerate options exposed to the UI dropdown. Used by both
            /// <c>PassthroughFrameSource</c> and the AprilTag detector since they share the
            /// same Meta SDK camera; FPS is enforced via coroutine timing, not at the SDK
            /// level, so any value is technically callable but these are the values we
            /// actively support.
            /// </summary>
            public static readonly int[] SUPPORTED_FPS = { 1, 5, 15, 24, 30, 48, 60 };
        }
    }
}
