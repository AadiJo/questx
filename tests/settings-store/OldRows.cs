using System;
using System.Linq;
using System.Text.Json;
using QuestX.Camera;
using SQLite;
using Rows = QuestX.Config.Config;

/// <summary>
/// The database as the previous app (ConfigManager) wrote and read it: one row with ID 1 per
/// table, ignored tag IDs in a child table, team -1 while an IP override is in use, and
/// detection mode 0. Until ConfigManager was removed, these checks ran it against the same
/// file; the literal rows here pin what it wrote, so old databases and downgrades stay covered.
/// </summary>
sealed class OldRows
{
    public Rows.Network Network = new Rows.Network { ID = 1 };
    public Rows.System System = new Rows.System { ID = 1 };
    public Rows.Camera Camera = new Rows.Camera { ID = 1 };
    public Rows.AprilTag AprilTag = new Rows.AprilTag { ID = 1 };
    public int[] IgnoredIds = Array.Empty<int>();
    public Rows.RobotMount RobotMount = new Rows.RobotMount { ID = 1 };
    public Rows.Logging Logging = new Rows.Logging { ID = 1 };

    /// <summary>What the previous app wrote when every setting differed from its default.</summary>
    public static OldRows Custom() =>
        new OldRows
        {
            Network = new Rows.Network
            {
                ID = 1,
                TeamNumber = -1,
                DebugIpOverride = "10.12.34.2",
                AllowedPoseResetTimeoutMs = 250,
            },
            System = new Rows.System { ID = 1, EnableAutoStartOnBoot = false },
            Camera = new Rows.Camera
            {
                ID = 1,
                EnablePassthroughStream = true,
                PassthroughStreamWidth = 640,
                PassthroughStreamHeight = 480,
                PassthroughStreamFramerate = 30,
                PassthroughStreamQuality = 60,
                EnableHighQualityStreams = true,
                Orientation = (int)CameraOrientation.LEFT,
                PreviewScale = 2,
            },
            AprilTag = new Rows.AprilTag
            {
                ID = 1,
                EnableAprilTagDetector = false,
                AprilTagDetectorMode = 0,
                AprilTagDetectorWidth = 1280,
                AprilTagDetectorHeight = 960,
                AprilTagDetectorFramerate = 60,
                AprilTagDetectorMaxDistance = 5.5,
                AprilTagDetectorMinimumNumberOfTags = 2,
                AprilTagFieldLayoutFile = "custom-field.json",
                AprilTagConfidencePreset = 2,
                AprilTagNoiseScale = 1.5,
                AprilTagDetectorBackend = (int)Rows.TagDetectorBackend.APRILTAG,
            },
            IgnoredIds = new[] { 3, 7, 1 },
            RobotMount = new Rows.RobotMount
            {
                ID = 1,
                RobotToQuestXMeters = 0.1,
                RobotToQuestYMeters = -0.2,
                RobotToQuestZMeters = 0.3,
                RobotToQuestRollDegrees = 5,
                RobotToQuestPitchDegrees = -10,
                RobotToQuestYawDegrees = 90,
            },
            Logging = new Rows.Logging { ID = 1, EnableDebugLogging = true },
        };

    /// <summary>Creates the previous app's tables and writes these rows, as it would have.</summary>
    public void Write(string path)
    {
        using var db = new SQLiteConnection(path);
        CreateTables(db);
        db.InsertOrReplace(Network);
        db.InsertOrReplace(System);
        db.InsertOrReplace(Camera);
        db.InsertOrReplace(AprilTag);
        db.InsertOrReplace(RobotMount);
        db.InsertOrReplace(Logging);
        db.Execute("DELETE FROM AprilTagIgnoredId WHERE AprilTagConfigId = 1");
        foreach (int id in IgnoredIds)
            db.Insert(new Rows.AprilTagIgnoredId { AprilTagConfigId = 1, IgnoredId = id });
    }

    /// <summary>Reads the rows the way the previous app did. Missing rows come back null.</summary>
    public static OldRows Read(string path)
    {
        using var db = new SQLiteConnection(path);
        return new OldRows
        {
            Network = db.Find<Rows.Network>(1),
            System = db.Find<Rows.System>(1),
            Camera = db.Find<Rows.Camera>(1),
            AprilTag = db.Find<Rows.AprilTag>(1),
            IgnoredIds = db.Table<Rows.AprilTagIgnoredId>()
                .Where(r => r.AprilTagConfigId == 1)
                .OrderBy(r => r.ID)
                .Select(r => r.IgnoredId)
                .ToArray(),
            RobotMount = db.Find<Rows.RobotMount>(1),
            Logging = db.Find<Rows.Logging>(1),
        };
    }

    /// <summary>Creates the previous app's tables without writing rows.</summary>
    public static void CreateTables(string path)
    {
        using var db = new SQLiteConnection(path);
        CreateTables(db);
    }

    static void CreateTables(SQLiteConnection db)
    {
        db.CreateTable<Rows.Network>();
        db.CreateTable<Rows.System>();
        db.CreateTable<Rows.Camera>();
        db.CreateTable<Rows.AprilTag>();
        db.CreateTable<Rows.AprilTagIgnoredId>();
        db.CreateTable<Rows.Logging>();
        db.CreateTable<Rows.RobotMount>();
    }

    /// <summary>Every row value, for comparing two sets of rows.</summary>
    public string Json =>
        JsonSerializer.Serialize(
            new object[] { Network, System, Camera, AprilTag, IgnoredIds, RobotMount, Logging }
        );
}
