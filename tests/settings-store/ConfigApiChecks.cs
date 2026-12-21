using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using QuestX.Config;
using QuestX.WebServer;

// POST /api/config as ConfigServer runs it, minus HTTP: Newtonsoft parses the body, then
// store.UpdateAsync applies ConfigUpdate.Apply. GET is ConfigUpdate.ToResponse.
static partial class Program
{
    const string ValidDetectorMode =
        "\"mode\":0,\"width\":1280,\"height\":1280,\"framerate\":30,\"ignoredIds\":[5],"
        + "\"maxDistance\":4.5,\"minimumNumberOfTags\":1";

    /// <summary>Posts a JSON body; returns the 400 message, or null when it applied.</summary>
    static async Task<string?> PostAsync(
        SettingsStore store,
        string json,
        bool cameraHasMode = true,
        bool layoutExists = true
    )
    {
        var request = JsonConvert.DeserializeObject<ConfigUpdateRequest>(json)!;
        try
        {
            await store.UpdateAsync(s =>
                ConfigUpdate.Apply(request, s, (_, _, _) => cameraHasMode, _ => layoutExists)
            );
            return null;
        }
        catch (SettingsRejected rejected)
        {
            return rejected.Message;
        }
    }

    static async Task ConfigApiChecks()
    {
        await GetAndPostAgree();
        await RejectedRequestsChangeNothing();
        await ClearingTheIpOverrideWorks();
    }

    // Failure: a field GET reports is read back into a different setting by POST, so saving the
    // dashboard's form changes something the user did not touch.
    static async Task GetAndPostAgree()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        string body = JsonConvert.SerializeObject(ConfigUpdate.ToResponse(Custom, 0));
        Check(await PostAsync(store, body) == null, "posting a GET body is accepted");
        Check(store.Current == Custom, "posting the custom GET body to defaults yields the custom fixture");

        int events = 0;
        store.Changed += (_, _) => events++;
        Check(await PostAsync(store, "{}") == null && events == 0, "an empty request changes nothing");
        Check(await PostAsync(store, body) == null && events == 0, "posting current values changes nothing");
        await store.CloseAsync();
    }

    // Failures the server had: a 200 for a value it never saved, a 400 after saving part of the
    // request, and an unimplemented mode that was saved and then stopped the next startup.
    static async Task RejectedRequestsChangeNothing()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        var before = store.Current;
        int events = 0;
        store.Changed += (_, _) => events++;

        var cases = new (string What, string Json, bool CameraHasMode, bool LayoutExists, string Message)[]
        {
            ("anchor-enhanced mode", "{\"aprilTagDetectorMode\":{" + ValidDetectorMode.Replace("\"mode\":0", "\"mode\":1") + "}}", true, true, "mode=1 is not supported"),
            ("team 99999", "{\"teamNumber\":99999}", true, true, "Team number 99999"),
            ("team 0", "{\"teamNumber\":0}", true, true, "Team number 0"),
            ("bad IP", "{\"debugIpOverride\":\"10.0.0\"}", true, true, "IPv4"),
            (
                "stream mode with a bad preset",
                "{\"streamMode\":{\"width\":640,\"height\":480,\"framerate\":30,\"quality\":50},"
                    + "\"aprilTagDetectorMode\":{" + ValidDetectorMode + ",\"confidencePreset\":9}}",
                true,
                true,
                "confidencePreset=9"
            ),
            ("team with a bad orientation", "{\"teamNumber\":254,\"cameraOrientation\":7}", true, true, "Camera orientation 7 is not supported"),
            ("preview scale 3", "{\"previewScale\":3}", true, true, "Preview scale 3 is not supported"),
            ("minimum tags 5", "{\"aprilTagDetectorMode\":{" + ValidDetectorMode.Replace("\"minimumNumberOfTags\":1", "\"minimumNumberOfTags\":5") + "}}", true, true, "minimumNumberOfTags=5"),
            ("noise 3", "{\"aprilTagDetectorMode\":{" + ValidDetectorMode + ",\"noiseScale\":3}}", true, true, "noiseScale=3"),
            ("backend 5", "{\"aprilTagDetectorMode\":{" + ValidDetectorMode + ",\"detector\":5}}", true, true, "detector=5"),
            ("mount 3 m", "{\"robotToQuest\":{\"x\":3,\"y\":0,\"z\":0,\"roll\":0,\"pitch\":0,\"yaw\":0}}", true, true, "translation"),
            ("unsupported camera mode", "{\"enableDebugLogging\":true,\"aprilTagDetectorMode\":{" + ValidDetectorMode + "}}", false, true, "not supported on this camera"),
            ("unknown layout", "{\"aprilTagDetectorMode\":{" + ValidDetectorMode + ",\"fieldLayoutFile\":\"nope.json\"}}", true, false, "Unknown field layout 'nope.json'"),
        };
        foreach (var (what, json, cameraHasMode, layoutExists, message) in cases)
        {
            string? rejected = await PostAsync(store, json, cameraHasMode, layoutExists);
            Check(rejected != null && rejected.Contains(message), $"{what} is rejected: {rejected}");
        }
        Check(store.Current == before && events == 0, "no rejected request changed a setting");
        await store.CloseAsync();
        Check(await ReadFromDiskAsync(path) == before, "no rejected request reached the disk");

        // The same detector mode applies when every field is valid.
        store = await LoadAsync(path);
        Check(
            await PostAsync(store, "{\"aprilTagDetectorMode\":{" + ValidDetectorMode + ",\"detector\":1}}") == null,
            "a valid detector mode applies"
        );
        var mode = store.Current.Detector.Mode;
        Check(
            mode.MaxDistance == 4.5 && mode.IgnoredIds.Count == 1 && mode.IgnoredIds[0] == 5
                && store.Current.Detector.Backend == QuestX.Config.Config.TagDetectorBackend.APRILTAG,
            "the detector mode and backend are saved"
        );
        await store.CloseAsync();
    }

    // Failure: the dashboard's "Clear override" sends an empty override, the server answers 200,
    // and the override stays.
    static async Task ClearingTheIpOverrideWorks()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        Check(await PostAsync(store, "{\"debugIpOverride\":\"10.0.0.2\"}") == null, "set an override");
        Check(store.Current.Robot == new RobotTarget.Address("10.0.0.2"), "the override is in use");

        Check(await PostAsync(store, "{\"debugIpOverride\":\"\"}") == null, "clear the override");
        Check(
            store.Current.Robot == new RobotTarget.Team(Settings.Defaults.Robot is RobotTarget.Team t ? t.Number : -1),
            "clearing returns to the default team"
        );
        await store.CloseAsync();
        Check(OldRows.Read(path).Network.DebugIpOverride == "", "the cleared override is saved");

        store = await LoadAsync(path);
        await PostAsync(store, "{\"teamNumber\":254}");
        Check(await PostAsync(store, "{\"debugIpOverride\":\"\"}") == null, "clearing with no override is accepted");
        Check(store.Current.Robot == new RobotTarget.Team(254), "clearing with no override keeps the team");

        await PostAsync(store, "{\"debugIpOverride\":\"10.0.0.2\"}");
        Check(
            await PostAsync(store, "{\"teamNumber\":1678,\"debugIpOverride\":\"\"}") == null
                && store.Current.Robot == new RobotTarget.Team(1678),
            "a team sent with an empty override replaces the override"
        );
        await store.CloseAsync();
    }
}
