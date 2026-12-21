using System;
using System.Collections.Generic;
using System.Linq;
using QuestX.Camera;
using QuestX.Core;
using RobotToQuest = QuestX.Config.Config.RobotToQuest;
using StreamMode = QuestX.Config.Config.StreamMode;
using TagDetectorBackend = QuestX.Config.Config.TagDetectorBackend;

namespace QuestX.Config
{
    /// <summary>
    /// Every user setting, as one immutable value. <see cref="SettingsStore"/> holds the current
    /// one; change it with <c>store.UpdateAsync(s =&gt; s with { ... })</c>. Two snapshots are
    /// equal when every setting is equal, so subscribers compare the part they use.
    /// </summary>
    public sealed record Settings(
        RobotTarget Robot,
        int AllowedPoseResetTimeoutMs,
        bool AutoStartOnBoot,
        StreamSettings Stream,
        DetectorSettings Detector,
        RobotToQuest RobotToQuest,
        bool DebugLogging
    )
    {
        /// <summary>A new install's settings: the database column defaults.</summary>
        public static Settings Defaults => SettingsRows.Read(SettingsRows.Empty);

        /// <summary>The preview scales the dashboard offers.</summary>
        public static bool IsValidPreviewScale(int scale) =>
            scale == 1 || scale == 2 || scale == 4 || scale == 8;

        /// <summary>
        /// Throws <see cref="SettingsRejected"/> naming the first rule these settings break.
        /// <see cref="SettingsStore.UpdateAsync"/> calls it, so a stored snapshot always passes.
        /// </summary>
        public void Validate()
        {
            switch (Robot)
            {
                case RobotTarget.Team team:
                    Require(
                        team.Number >= QuestXConstants.Network.MIN_TEAM_NUMBER
                            && team.Number <= QuestXConstants.Network.MAX_TEAM_NUMBER,
                        $"Team number {team.Number} is out of range. Use "
                            + $"{QuestXConstants.Network.MIN_TEAM_NUMBER} to "
                            + $"{QuestXConstants.Network.MAX_TEAM_NUMBER}."
                    );
                    break;
                case RobotTarget.Address address:
                    Require(
                        RobotTarget.IsIPv4(address.Ip),
                        $"Debug IP override '{address.Ip}' is not an IPv4 address such as 10.0.0.2."
                    );
                    break;
                default:
                    throw new SettingsRejected("A robot team number or IP address is required.");
            }

            Require(
                CameraOrientationMath.IsValid((int)Stream.Orientation),
                $"Camera orientation {(int)Stream.Orientation} is not supported. "
                    + "Use 0 (normal), 1 (upside-down), 2 (left), or 3 (right)."
            );
            Require(
                IsValidPreviewScale(Stream.PreviewScale),
                $"Preview scale {Stream.PreviewScale} is not supported. "
                    + "Use 1 (full), 2 (half), 4 (quarter), or 8 (eighth)."
            );

            var mode = Detector.Mode;
            Require(
                mode.Width > 0 && mode.Height > 0 && mode.Framerate > 0,
                $"Detection mode {mode.Width}x{mode.Height} @ {mode.Framerate}fps is not a camera mode."
            );
            Require(
                QuestXConstants.AprilTag.MINIMUM_TAGS_OPTIONS.Contains(mode.MinimumNumberOfTags),
                $"minimumNumberOfTags={mode.MinimumNumberOfTags} is not in the supported set "
                    + "[1, 2, 3, 4]. Use one of those values."
            );
            Require(
                Enum.IsDefined(typeof(TagDetectorBackend), Detector.Backend),
                $"detector={(int)Detector.Backend} is out of range. "
                    + "Allowed: 0 (Napa), 1 (AprilTag)."
            );
            Require(
                !string.IsNullOrEmpty(Detector.FieldLayoutFile),
                "A field layout file is required."
            );
            Require(
                Detector.LegacyConfidencePreset >= 0 && Detector.LegacyConfidencePreset <= 3,
                $"confidencePreset={Detector.LegacyConfidencePreset} is out of range. "
                    + "Allowed: 0 (Permissive), 1 (Balanced), 2 (Strict), 3 (Debug)."
            );
            Require(
                Detector.LegacyNoiseScale >= 0.5 && Detector.LegacyNoiseScale <= 2.0,
                $"noiseScale={Detector.LegacyNoiseScale} is out of range. Allowed: [0.5, 2.0]."
            );

            if (!RobotToQuest.IsValid(out string reason))
            {
                throw new SettingsRejected(reason);
            }
        }

        private static void Require(bool ok, string message)
        {
            if (!ok)
            {
                throw new SettingsRejected(message);
            }
        }
    }

    /// <summary>
    /// Where NetworkTables finds the robot: its team number, or (for debugging) a fixed IPv4
    /// address. Exactly one applies.
    /// </summary>
    public abstract record RobotTarget
    {
        private RobotTarget() { }

        public sealed record Team(int Number) : RobotTarget;

        public sealed record Address(string Ip) : RobotTarget;

        /// <summary>True for four dot-separated numbers from 0 to 255.</summary>
        public static bool IsIPv4(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            string[] parts = text.Split('.');
            return parts.Length == 4
                && parts.All(p => int.TryParse(p, out int n) && n >= 0 && n <= 255);
        }
    }

    /// <summary>The passthrough camera stream and the AprilTag preview drawn from it.</summary>
    /// <param name="Enabled">Whether the stream is served over NT and the web UI.</param>
    /// <param name="Mode">Requested stream size, frame rate and JPEG quality. The stream may
    /// run a nearby camera mode and write that back.</param>
    /// <param name="HighQuality">Whether modes above 640x480 are allowed.</param>
    /// <param name="Orientation">How the headset is rolled on its mount. Streams, previews and
    /// tag angles are rotated to match; poses are not.</param>
    /// <param name="PreviewScale">AprilTag preview downscale per side: 1, 2, 4 or 8.</param>
    public sealed record StreamSettings(
        bool Enabled,
        StreamMode Mode,
        bool HighQuality,
        CameraOrientation Orientation,
        int PreviewScale
    );

    /// <summary>The AprilTag detector.</summary>
    /// <param name="Enabled">Whether the detector runs.</param>
    /// <param name="Mode">Camera mode and detection limits.</param>
    /// <param name="Backend">Which native detector finds tags.</param>
    /// <param name="FieldLayoutFile">Field layout loaded at startup. Changes apply on restart,
    /// so nothing subscribes to it.</param>
    /// <param name="LegacyConfidencePreset">Kept so a downgraded app reads its old value.
    /// Nothing uses it.</param>
    /// <param name="LegacyNoiseScale">Kept so a downgraded app reads its old value. Nothing
    /// uses it.</param>
    public sealed record DetectorSettings(
        bool Enabled,
        DetectorMode Mode,
        TagDetectorBackend Backend,
        string FieldLayoutFile,
        int LegacyConfidencePreset,
        double LegacyNoiseScale
    );

    /// <summary>The camera mode the detector reserves and the limits on what it reports.</summary>
    /// <param name="Width">Camera width in pixels.</param>
    /// <param name="Height">Camera height in pixels.</param>
    /// <param name="Framerate">Frames per second the detector processes.</param>
    /// <param name="IgnoredIds">Tag IDs dropped before the solve. Empty detects every tag.</param>
    /// <param name="MaxDistance">Farthest tag used, in meters.</param>
    /// <param name="MinimumNumberOfTags">Fewest tags a reported pose may use.</param>
    public sealed record DetectorMode(
        int Width,
        int Height,
        int Framerate,
        IReadOnlyList<int> IgnoredIds,
        double MaxDistance,
        int MinimumNumberOfTags
    )
    {
        // Records compare lists by reference; compare the IDs instead.
        public bool Equals(DetectorMode other) =>
            other is not null
            && Width == other.Width
            && Height == other.Height
            && Framerate == other.Framerate
            && IgnoredIds.SequenceEqual(other.IgnoredIds)
            && MaxDistance.Equals(other.MaxDistance)
            && MinimumNumberOfTags == other.MinimumNumberOfTags;

        public override int GetHashCode() =>
            HashCode.Combine(Width, Height, Framerate, IgnoredIds.Count, MaxDistance);

        public override string ToString() =>
            $"{Width}x{Height}@{Framerate}fps, ignored [{string.Join(", ", IgnoredIds)}], "
            + $"max {MaxDistance} m, min {MinimumNumberOfTags} tags";
    }

    /// <summary>Thrown when a settings update breaks a rule. Its message is safe to show users.</summary>
    public sealed class SettingsRejected : Exception
    {
        public SettingsRejected(string message)
            : base(message) { }
    }
}
