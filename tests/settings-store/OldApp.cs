using System.IO;
using System.Linq;
using System.Threading.Tasks;
using QuestX.Config;

namespace UnityEngine
{
    // ConfigManager reads its database path once, from here. Set it before first use.
    public static class Application
    {
        public static string persistentDataPath { get; set; } = "";
    }
}

/// <summary>
/// The app before SettingsStore: ConfigManager over one fixed database file. Opening it runs the
/// old migrations; Read() reports what its getters return, mapped into a Settings snapshot.
/// </summary>
static class OldApp
{
    public static string DatabasePath =>
        Path.Combine(UnityEngine.Application.persistentDataPath, "config.db");

    public static async Task<ConfigManager> OpenAsync()
    {
        var manager = new ConfigManager();
        await manager.OpenAsync();
        return manager;
    }

    /// <summary>Removes the old app's database so the next open starts from an empty file.</summary>
    public static void Delete()
    {
        if (File.Exists(DatabasePath))
            File.Delete(DatabasePath);
    }

    public static async Task<Settings> ReadAsync(ConfigManager m)
    {
        int team = await m.GetTeamNumberAsync();
        string ip = await m.GetDebugIpOverrideAsync();
        var mode = await m.GetAprilTagDetectorModeAsync();
        return new Settings(
            string.IsNullOrEmpty(ip) ? new RobotTarget.Team(team) : new RobotTarget.Address(ip),
            await m.GetAllowedPoseResetTimeoutMsAsync(),
            await m.GetEnableAutoStartOnBootAsync(),
            new StreamSettings(
                await m.GetEnablePassthroughStreamAsync(),
                await m.GetPassthroughStreamModeAsync(),
                await m.GetEnableHighQualityStreamsAsync(),
                await m.GetCameraOrientationAsync(),
                await m.GetPreviewScaleAsync()
            ),
            new DetectorSettings(
                await m.GetEnableAprilTagDetectorAsync(),
                new DetectorMode(
                    mode.Width,
                    mode.Height,
                    mode.Framerate,
                    mode.IgnoredIds.ToArray(),
                    mode.MaxDistance,
                    mode.MinimumNumberOfTags
                ),
                await m.GetAprilTagDetectorBackendAsync(),
                await m.GetAprilTagFieldLayoutFileAsync(),
                await m.GetAprilTagConfidencePresetAsync(),
                await m.GetAprilTagNoiseScaleAsync()
            ),
            await m.GetRobotToQuestAsync(),
            await m.GetEnableDebugLoggingAsync()
        );
    }
}
