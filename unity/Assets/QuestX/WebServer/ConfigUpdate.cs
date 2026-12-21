using System;
using System.Linq;
using QuestX.Camera;
using QuestX.Config;
using QuestX.Core;
using RobotToQuest = QuestX.Config.Config.RobotToQuest;
using StreamMode = QuestX.Config.Config.StreamMode;
using TagDetectorBackend = QuestX.Config.Config.TagDetectorBackend;

namespace QuestX.WebServer
{
    /// <summary>
    /// Maps settings to and from the web API's config JSON (GET and POST /api/config).
    /// ConfigServer applies a request with
    /// <c>store.UpdateAsync(s =&gt; ConfigUpdate.Apply(request, s, ...))</c>, so a request
    /// either changes every field it names or, when one is rejected, none.
    /// </summary>
    public static class ConfigUpdate
    {
        /// <summary>The only detection mode: PnP without spatial anchors.</summary>
        public const int TraditionalDetectionMode = 0;

        /// <summary>
        /// Returns <paramref name="current"/> with the fields <paramref name="request"/> sets.
        /// Throws <see cref="SettingsRejected"/> for an unimplemented detection mode, a detector
        /// mode the camera does not offer, or an unknown field layout;
        /// <see cref="Settings.Validate"/> checks everything else after this returns.
        /// </summary>
        /// <param name="request">The parsed request body. Null fields are left unchanged.</param>
        /// <param name="current">The settings to change.</param>
        /// <param name="isSupportedDetectorMode">Whether the camera offers width x height at
        /// the frame rate.</param>
        /// <param name="isKnownFieldLayout">Whether a bundled or uploaded layout has this file
        /// name.</param>
        public static Settings Apply(
            ConfigUpdateRequest request,
            Settings current,
            Func<int, int, int, bool> isSupportedDetectorMode,
            Func<string, bool> isKnownFieldLayout
        )
        {
            var s = current;
            if (request.TeamNumber.HasValue)
            {
                s = s with { Robot = new RobotTarget.Team(request.TeamNumber.Value) };
            }
            if (request.debugIpOverride != null)
            {
                if (request.debugIpOverride.Length > 0)
                {
                    s = s with { Robot = new RobotTarget.Address(request.debugIpOverride) };
                }
                else if (s.Robot is RobotTarget.Address)
                {
                    // An empty override clears it. The team in use before it is not stored,
                    // so connection returns to the default team until one is set.
                    s = s with
                    {
                        Robot = new RobotTarget.Team(QuestXConstants.Network.DEFAULT_TEAM_NUMBER),
                    };
                }
            }
            if (request.AllowedPoseResetTimeoutMs.HasValue)
            {
                s = s with { AllowedPoseResetTimeoutMs = request.AllowedPoseResetTimeoutMs.Value };
            }
            if (request.EnableAutoStartOnBoot.HasValue)
            {
                s = s with { AutoStartOnBoot = request.EnableAutoStartOnBoot.Value };
            }

            var stream = s.Stream;
            if (request.EnablePassthroughStream.HasValue)
            {
                stream = stream with { Enabled = request.EnablePassthroughStream.Value };
            }
            if (request.EnableHighQualityStream.HasValue)
            {
                stream = stream with { HighQuality = request.EnableHighQualityStream.Value };
            }
            if (request.CameraOrientation.HasValue)
            {
                stream = stream with
                {
                    Orientation = (CameraOrientation)request.CameraOrientation.Value,
                };
            }
            if (request.PreviewScale.HasValue)
            {
                stream = stream with { PreviewScale = request.PreviewScale.Value };
            }
            if (request.StreamMode != null)
            {
                var m = request.StreamMode;
                stream = stream with
                {
                    Mode = new StreamMode(m.width, m.height, m.framerate, m.quality),
                };
            }
            s = s with { Stream = stream };

            if (request.RobotToQuest != null)
            {
                var m = request.RobotToQuest;
                s = s with
                {
                    RobotToQuest = new RobotToQuest(m.x, m.y, m.z, m.roll, m.pitch, m.yaw),
                };
            }

            var detector = s.Detector;
            if (request.AprilTagDetectorMode != null)
            {
                var atm = request.AprilTagDetectorMode;
                if (atm.mode != TraditionalDetectionMode)
                {
                    throw new SettingsRejected(
                        $"mode={atm.mode} is not supported. Use 0 (traditional)."
                    );
                }
                // The UI's dropdown comes from /api/apriltag-video-modes too, so this should
                // only fire for direct API callers and scripts.
                if (!isSupportedDetectorMode(atm.width, atm.height, atm.framerate))
                {
                    throw new SettingsRejected(
                        $"Resolution {atm.width}x{atm.height} @ {atm.framerate}fps is not supported on this camera. "
                            + "Use GET /api/apriltag-video-modes to list valid combinations."
                    );
                }
                detector = detector with
                {
                    Mode = new DetectorMode(
                        atm.width,
                        atm.height,
                        atm.framerate,
                        atm.ignoredIds ?? Array.Empty<int>(),
                        atm.maxDistance,
                        atm.minimumNumberOfTags
                    ),
                };

                // Field layout applies on restart.
                if (!string.IsNullOrEmpty(atm.fieldLayoutFile))
                {
                    if (!isKnownFieldLayout(atm.fieldLayoutFile))
                    {
                        throw new SettingsRejected(
                            $"Unknown field layout '{atm.fieldLayoutFile}'. "
                                + "Use GET /api/apriltag-field-layouts to list valid options."
                        );
                    }
                    detector = detector with { FieldLayoutFile = atm.fieldLayoutFile };
                }

                // Legacy Quest-fusion values, kept for downgrade compatibility only.
                if (atm.confidencePreset.HasValue)
                {
                    detector = detector with
                    {
                        LegacyConfidencePreset = atm.confidencePreset.Value,
                    };
                }
                if (atm.noiseScale.HasValue)
                {
                    detector = detector with { LegacyNoiseScale = atm.noiseScale.Value };
                }
                if (atm.detector.HasValue)
                {
                    detector = detector with { Backend = (TagDetectorBackend)atm.detector.Value };
                }
            }
            if (request.EnableAprilTagDetector.HasValue)
            {
                detector = detector with { Enabled = request.EnableAprilTagDetector.Value };
            }
            s = s with { Detector = detector };

            if (request.EnableDebugLogging.HasValue)
            {
                s = s with { DebugLogging = request.EnableDebugLogging.Value };
            }
            return s;
        }

        /// <summary>The GET /api/config body for <paramref name="settings"/>.</summary>
        public static ConfigResponse ToResponse(Settings settings, long timestamp)
        {
            var stream = settings.Stream;
            var detector = settings.Detector;
            var mode = detector.Mode;
            var r = settings.RobotToQuest;
            return new ConfigResponse
            {
                success = true,
                // As stored: team -1 and the address while an IP override is in use.
                teamNumber = settings.Robot is RobotTarget.Team team
                    ? team.Number
                    : QuestXConstants.Network.TEAM_NUMBER_DISABLED,
                debugIpOverride = settings.Robot is RobotTarget.Address address ? address.Ip : "",
                allowedPoseResetTimeoutMs = settings.AllowedPoseResetTimeoutMs,
                enableAutoStartOnBoot = settings.AutoStartOnBoot,
                enablePassthroughStream = stream.Enabled,
                enableHighQualityStream = stream.HighQuality,
                cameraOrientation = (int)stream.Orientation,
                previewScale = stream.PreviewScale,
                robotToQuest = new RobotToQuestModel
                {
                    x = r.XMeters,
                    y = r.YMeters,
                    z = r.ZMeters,
                    roll = r.RollDegrees,
                    pitch = r.PitchDegrees,
                    yaw = r.YawDegrees,
                },
                streamMode = new StreamModeModel
                {
                    width = stream.Mode.Width,
                    height = stream.Mode.Height,
                    framerate = stream.Mode.Framerate,
                    quality = stream.Mode.Quality,
                },
                enableAprilTagDetector = detector.Enabled,
                aprilTagDetectorMode = new AprilTagDetectorModeModel
                {
                    mode = TraditionalDetectionMode,
                    width = mode.Width,
                    height = mode.Height,
                    framerate = mode.Framerate,
                    ignoredIds = mode.IgnoredIds.ToArray(),
                    maxDistance = mode.MaxDistance,
                    minimumNumberOfTags = mode.MinimumNumberOfTags,
                    fieldLayoutFile = detector.FieldLayoutFile,
                    confidencePreset = detector.LegacyConfidencePreset,
                    noiseScale = detector.LegacyNoiseScale,
                    detector = (int)detector.Backend,
                },
                enableDebugLogging = settings.DebugLogging,
                timestamp = timestamp,
            };
        }
    }
}
