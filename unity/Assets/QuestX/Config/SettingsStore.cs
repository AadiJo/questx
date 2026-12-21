using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using QuestX.Camera;
using QuestX.Core;
using QuestX.Utils;
using SQLite;

namespace QuestX.Config
{
    /// <summary>
    /// Holds the app's <see cref="Settings"/> and saves them to a SQLite file.
    ///
    /// Startup: <see cref="LoadAsync"/> on the main thread (no events), construct and subscribe
    /// every subsystem, then <see cref="PublishInitial"/>. After that, <see cref="UpdateAsync"/>
    /// is the only way settings change. The file keeps the schema in <see cref="Config"/>, so a
    /// downgraded app reads it unchanged.
    /// </summary>
    public sealed class SettingsStore
    {
        private readonly string databasePath;
        private readonly SemaphoreSlim updates = new SemaphoreSlim(1, 1);
        private SQLiteAsyncConnection connection;
        private SynchronizationContext context;
        private Settings current;

        public SettingsStore(string databasePath)
        {
            this.databasePath = databasePath;
        }

        /// <summary>The settings now. Safe to read from any thread once loaded.</summary>
        public Settings Current => Volatile.Read(ref current);

        /// <summary>
        /// Raised once per change with (previous, current), after the change is saved, in the
        /// order the changes were made. Previous is null only for <see cref="PublishInitial"/>.
        /// Handlers run on the thread that called <see cref="LoadAsync"/> (Unity's main thread),
        /// so compare the part you use: <c>if (old?.Stream != now.Stream) Apply(now.Stream);</c>
        /// </summary>
        public event Action<Settings, Settings> Changed;

        /// <summary>
        /// Opens the file, creating missing tables, and reads the settings. Stored values the app
        /// cannot use fall back to their defaults. Raises no event.
        /// </summary>
        public async Task LoadAsync()
        {
            context = SynchronizationContext.Current;
            SQLitePCL.Batteries_V2.Init();
            connection = new SQLiteAsyncConnection(databasePath);
            await connection.CreateTableAsync<Config.Network>();
            await connection.CreateTableAsync<Config.System>();
            await connection.CreateTableAsync<Config.Camera>();
            await connection.CreateTableAsync<Config.AprilTag>();
            await connection.CreateTableAsync<Config.AprilTagIgnoredId>();
            await connection.CreateTableAsync<Config.Logging>();
            await connection.CreateTableAsync<Config.RobotMount>();

            var ignored = await connection
                .Table<Config.AprilTagIgnoredId>()
                .Where(r => r.AprilTagConfigId == SettingsRows.RowId)
                .OrderBy(r => r.ID)
                .ToListAsync();
            var rows = new SettingsRows(
                await connection.FindAsync<Config.Network>(SettingsRows.RowId)
                    ?? new Config.Network(),
                await connection.FindAsync<Config.System>(SettingsRows.RowId)
                    ?? new Config.System(),
                await connection.FindAsync<Config.Camera>(SettingsRows.RowId)
                    ?? new Config.Camera(),
                await connection.FindAsync<Config.AprilTag>(SettingsRows.RowId)
                    ?? new Config.AprilTag(),
                ignored.Select(r => r.IgnoredId).ToArray(),
                await connection.FindAsync<Config.RobotMount>(SettingsRows.RowId)
                    ?? new Config.RobotMount(),
                await connection.FindAsync<Config.Logging>(SettingsRows.RowId)
                    ?? new Config.Logging()
            );
            Volatile.Write(ref current, SettingsRows.Read(rows));
            QueuedLogger.Log($"Settings loaded from {databasePath}");
        }

        /// <summary>
        /// Raises <see cref="Changed"/> with (null, Current) on this thread, so every subscriber
        /// applies the loaded settings. Call once, after everything has subscribed.
        /// </summary>
        public void PublishInitial() => Changed?.Invoke(null, Current);

        /// <summary>
        /// Applies <paramref name="change"/> to the current settings, checks the result with
        /// <see cref="Settings.Validate"/>, saves every table in one transaction, then raises
        /// <see cref="Changed"/>. Updates run one at a time, so each sees the last one's result.
        /// An unchanged result saves nothing and raises nothing.
        ///
        /// Throws <see cref="SettingsRejected"/> when the result breaks a rule; the change may
        /// throw it too for checks that need runtime state (such as the camera's modes). Any
        /// exception leaves the settings and the file as they were.
        /// </summary>
        public async Task UpdateAsync(Func<Settings, Settings> change)
        {
            await updates.WaitAsync().ConfigureAwait(false);
            try
            {
                var previous = current;
                var next = change(previous);
                next.Validate();
                if (next.Equals(previous))
                {
                    return;
                }
                var rows = SettingsRows.From(next);
                await connection.RunInTransactionAsync(rows.Save).ConfigureAwait(false);
                Volatile.Write(ref current, next);
                QueuedLogger.Log($"Settings updated: {Describe(previous, next)}");
                // Queued before the next update can start, so handlers see changes in order.
                Raise(previous, next);
            }
            finally
            {
                updates.Release();
            }
        }

        /// <summary>Closes the file. Call once, at shutdown.</summary>
        public async Task CloseAsync()
        {
            if (connection != null)
            {
                await connection.CloseAsync();
                connection = null;
            }
        }

        private void Raise(Settings previous, Settings next)
        {
            if (context == null)
            {
                Changed?.Invoke(previous, next);
            }
            else
            {
                context.Post(_ => Changed?.Invoke(previous, next), null);
            }
        }

        private static string Describe(Settings previous, Settings next)
        {
            var parts = new List<string>();
            void Add<T>(string name, T before, T after)
            {
                if (!EqualityComparer<T>.Default.Equals(before, after))
                {
                    parts.Add($"{name} = {after}");
                }
            }
            Add("Robot", previous.Robot, next.Robot);
            Add(
                "AllowedPoseResetTimeoutMs",
                previous.AllowedPoseResetTimeoutMs,
                next.AllowedPoseResetTimeoutMs
            );
            Add("AutoStartOnBoot", previous.AutoStartOnBoot, next.AutoStartOnBoot);
            Add("Stream", previous.Stream, next.Stream);
            Add("Detector", previous.Detector, next.Detector);
            Add("RobotToQuest", previous.RobotToQuest, next.RobotToQuest);
            Add("DebugLogging", previous.DebugLogging, next.DebugLogging);
            return string.Join("; ", parts);
        }
    }

    /// <summary>
    /// The database rows behind one <see cref="Settings"/> value. Every table holds one row with
    /// ID 1; ignored tag IDs are a child table.
    /// </summary>
    internal sealed class SettingsRows
    {
        public const int RowId = 1;

        public static SettingsRows Empty =>
            new SettingsRows(
                new Config.Network(),
                new Config.System(),
                new Config.Camera(),
                new Config.AprilTag(),
                Array.Empty<int>(),
                new Config.RobotMount(),
                new Config.Logging()
            );

        public readonly Config.Network Network;
        public readonly Config.System System;
        public readonly Config.Camera Camera;
        public readonly Config.AprilTag AprilTag;
        public readonly int[] IgnoredIds;
        public readonly Config.RobotMount RobotMount;
        public readonly Config.Logging Logging;

        public SettingsRows(
            Config.Network network,
            Config.System system,
            Config.Camera camera,
            Config.AprilTag aprilTag,
            int[] ignoredIds,
            Config.RobotMount robotMount,
            Config.Logging logging
        )
        {
            Network = network;
            System = system;
            Camera = camera;
            AprilTag = aprilTag;
            IgnoredIds = ignoredIds;
            RobotMount = robotMount;
            Logging = logging;
        }

        /// <summary>
        /// Builds settings from stored rows. A stored value the app cannot use (from an old build,
        /// an uploaded file, or the unimplemented anchor mode) falls back to its column default,
        /// so the result always passes <see cref="Settings.Validate"/>.
        /// </summary>
        public static Settings Read(SettingsRows rows)
        {
            var empty = Empty;
            var network = rows.Network;
            var camera = rows.Camera;
            var tags = rows.AprilTag;
            var mount = rows.RobotMount;

            RobotTarget robot;
            if (RobotTarget.IsIPv4(network.DebugIpOverride))
            {
                robot = new RobotTarget.Address(network.DebugIpOverride);
            }
            else if (
                network.TeamNumber >= QuestXConstants.Network.MIN_TEAM_NUMBER
                && network.TeamNumber <= QuestXConstants.Network.MAX_TEAM_NUMBER
            )
            {
                robot = new RobotTarget.Team(network.TeamNumber);
            }
            else
            {
                robot = new RobotTarget.Team(empty.Network.TeamNumber);
            }

            var stream = new StreamSettings(
                camera.EnablePassthroughStream,
                new Config.StreamMode(
                    camera.PassthroughStreamWidth,
                    camera.PassthroughStreamHeight,
                    camera.PassthroughStreamFramerate,
                    camera.PassthroughStreamQuality
                ),
                camera.EnableHighQualityStreams,
                CameraOrientationMath.IsValid(camera.Orientation)
                    ? (CameraOrientation)camera.Orientation
                    : CameraOrientation.NORMAL,
                // Databases from before this setting existed read 0 here.
                Settings.IsValidPreviewScale(camera.PreviewScale)
                    ? camera.PreviewScale
                    : empty.Camera.PreviewScale
            );

            bool sizeUsable =
                tags.AprilTagDetectorWidth > 0
                && tags.AprilTagDetectorHeight > 0
                && tags.AprilTagDetectorFramerate > 0;
            var sizeSource = sizeUsable ? tags : empty.AprilTag;
            var mode = new DetectorMode(
                sizeSource.AprilTagDetectorWidth,
                sizeSource.AprilTagDetectorHeight,
                sizeSource.AprilTagDetectorFramerate,
                rows.IgnoredIds,
                tags.AprilTagDetectorMaxDistance,
                QuestXConstants.AprilTag.MINIMUM_TAGS_OPTIONS.Contains(
                    tags.AprilTagDetectorMinimumNumberOfTags
                )
                    ? tags.AprilTagDetectorMinimumNumberOfTags
                    : empty.AprilTag.AprilTagDetectorMinimumNumberOfTags
            );
            var detector = new DetectorSettings(
                tags.EnableAprilTagDetector,
                mode,
                Enum.IsDefined(typeof(Config.TagDetectorBackend), tags.AprilTagDetectorBackend)
                    ? (Config.TagDetectorBackend)tags.AprilTagDetectorBackend
                    : Config.TagDetectorBackend.NAPA,
                string.IsNullOrEmpty(tags.AprilTagFieldLayoutFile)
                    ? empty.AprilTag.AprilTagFieldLayoutFile
                    : tags.AprilTagFieldLayoutFile,
                tags.AprilTagConfidencePreset >= 0 && tags.AprilTagConfidencePreset <= 3
                    ? tags.AprilTagConfidencePreset
                    : empty.AprilTag.AprilTagConfidencePreset,
                tags.AprilTagNoiseScale >= 0.5 && tags.AprilTagNoiseScale <= 2.0
                    ? tags.AprilTagNoiseScale
                    : empty.AprilTag.AprilTagNoiseScale
            );

            var robotToQuest = new Config.RobotToQuest(
                mount.RobotToQuestXMeters,
                mount.RobotToQuestYMeters,
                mount.RobotToQuestZMeters,
                mount.RobotToQuestRollDegrees,
                mount.RobotToQuestPitchDegrees,
                mount.RobotToQuestYawDegrees
            );
            if (!robotToQuest.IsValid(out _))
            {
                robotToQuest = new Config.RobotToQuest(0, 0, 0, 0, 0, 0);
            }

            return new Settings(
                robot,
                network.AllowedPoseResetTimeoutMs,
                rows.System.EnableAutoStartOnBoot,
                stream,
                detector,
                robotToQuest,
                rows.Logging.EnableDebugLogging
            );
        }

        /// <summary>The rows that store <paramref name="settings"/>.</summary>
        public static SettingsRows From(Settings settings)
        {
            var network = new Config.Network
            {
                ID = RowId,
                AllowedPoseResetTimeoutMs = settings.AllowedPoseResetTimeoutMs,
            };
            switch (settings.Robot)
            {
                case RobotTarget.Team team:
                    network.TeamNumber = team.Number;
                    network.DebugIpOverride = "";
                    break;
                case RobotTarget.Address address:
                    // A downgraded app reads team -1 as "IP override in use".
                    network.TeamNumber = QuestXConstants.Network.TEAM_NUMBER_DISABLED;
                    network.DebugIpOverride = address.Ip;
                    break;
            }

            var stream = settings.Stream;
            var detector = settings.Detector;
            var mode = detector.Mode;
            var r = settings.RobotToQuest;
            return new SettingsRows(
                network,
                new Config.System { ID = RowId, EnableAutoStartOnBoot = settings.AutoStartOnBoot },
                new Config.Camera
                {
                    ID = RowId,
                    EnablePassthroughStream = stream.Enabled,
                    PassthroughStreamWidth = stream.Mode.Width,
                    PassthroughStreamHeight = stream.Mode.Height,
                    PassthroughStreamFramerate = stream.Mode.Framerate,
                    PassthroughStreamQuality = stream.Mode.Quality,
                    EnableHighQualityStreams = stream.HighQuality,
                    Orientation = (int)stream.Orientation,
                    PreviewScale = stream.PreviewScale,
                },
                new Config.AprilTag
                {
                    ID = RowId,
                    EnableAprilTagDetector = detector.Enabled,
                    // The anchor-enhanced mode was never implemented; always store traditional.
                    AprilTagDetectorMode = (int)
                        Config.AprilTagDetectorMode.DetectionMode.TRADITIONAL,
                    AprilTagDetectorWidth = mode.Width,
                    AprilTagDetectorHeight = mode.Height,
                    AprilTagDetectorFramerate = mode.Framerate,
                    AprilTagDetectorMaxDistance = mode.MaxDistance,
                    AprilTagDetectorMinimumNumberOfTags = mode.MinimumNumberOfTags,
                    AprilTagFieldLayoutFile = detector.FieldLayoutFile,
                    AprilTagConfidencePreset = detector.LegacyConfidencePreset,
                    AprilTagNoiseScale = detector.LegacyNoiseScale,
                    AprilTagDetectorBackend = (int)detector.Backend,
                },
                mode.IgnoredIds.ToArray(),
                new Config.RobotMount
                {
                    ID = RowId,
                    RobotToQuestXMeters = r.XMeters,
                    RobotToQuestYMeters = r.YMeters,
                    RobotToQuestZMeters = r.ZMeters,
                    RobotToQuestRollDegrees = r.RollDegrees,
                    RobotToQuestPitchDegrees = r.PitchDegrees,
                    RobotToQuestYawDegrees = r.YawDegrees,
                },
                new Config.Logging { ID = RowId, EnableDebugLogging = settings.DebugLogging }
            );
        }

        /// <summary>Writes every row. Run inside a transaction.</summary>
        public void Save(SQLiteConnection db)
        {
            db.InsertOrReplace(Network);
            db.InsertOrReplace(System);
            db.InsertOrReplace(Camera);
            db.InsertOrReplace(AprilTag);
            db.InsertOrReplace(RobotMount);
            db.InsertOrReplace(Logging);
            db.Execute("DELETE FROM AprilTagIgnoredId WHERE AprilTagConfigId = ?", RowId);
            foreach (int id in IgnoredIds)
            {
                db.Insert(
                    new Config.AprilTagIgnoredId { AprilTagConfigId = RowId, IgnoredId = id }
                );
            }
        }
    }
}
