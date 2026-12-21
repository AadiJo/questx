using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using QuestX.Camera;
using QuestX.Config;
using SQLite;
using Rows = QuestX.Config.Config;

static class Program
{
    static int checks;

    static void Check(bool ok, string what)
    {
        if (!ok)
            throw new Exception("FAIL: " + what);
        checks++;
    }

    static string root = "";

    static string NewDatabasePath()
    {
        string dir = Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "config.db");
    }

    static async Task<SettingsStore> LoadAsync(string path)
    {
        var store = new SettingsStore(path);
        await store.LoadAsync();
        return store;
    }

    /// <summary>Loads the file in a fresh store, so the result is what is on disk.</summary>
    static async Task<Settings> ReadFromDiskAsync(string path)
    {
        var store = await LoadAsync(path);
        var settings = store.Current;
        await store.CloseAsync();
        return settings;
    }

    static async Task<SettingsRejected?> RejectionAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (SettingsRejected rejected)
        {
            return rejected;
        }
    }

    // Every field differs from its default.
    static readonly Settings Custom = new Settings(
        new RobotTarget.Address("10.12.34.2"),
        250,
        false,
        new StreamSettings(
            true,
            new Rows.StreamMode(640, 480, 30, 60),
            true,
            CameraOrientation.LEFT,
            2
        ),
        new DetectorSettings(
            false,
            new DetectorMode(1280, 960, 60, new[] { 3, 7, 1 }, 5.5, 2),
            Rows.TagDetectorBackend.APRILTAG,
            "custom-field.json",
            2,
            1.5
        ),
        new Rows.RobotToQuest(0.1, -0.2, 0.3, 5, -10, 90),
        true
    );

    static async Task<int> Main()
    {
        root = Path.Combine(Path.GetTempPath(), "questx-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        UnityEngine.Application.persistentDataPath = Path.Combine(root, "old-app");
        Directory.CreateDirectory(UnityEngine.Application.persistentDataPath);
        try
        {
            await DefaultsAreAnEmptyDatabase();
            await OldDatabasesLoadLikeTheOldGetters();
            await SavedSettingsReadBackInTheOldApp();
            await UnusableStoredValuesLoadAsValidSettings();
            RulesRejectWhatTheAppCannotUse();
            await RejectedUpdatesSaveNothing();
            await ThrowingChangesSaveNothing();
            await ConcurrentUpdatesAllSurvive();
            await UnchangedUpdatesRaiseNothing();
            await ChangedCarriesPreviousAndCurrent();
            await ChangedRunsOnTheLoadingContext();
            await ResetRestoresDefaults();
            Console.WriteLine($"PASS: {checks} checks");
            return 0;
        }
        finally
        {
            SQLiteAsyncConnection.ResetPool();
            try
            {
                Directory.Delete(root, true);
            }
            catch (IOException) { }
        }
    }

    // Failure: defaults drift from the schema's column defaults, so "reset" and "new install"
    // disagree.
    static async Task DefaultsAreAnEmptyDatabase()
    {
        Settings.Defaults.Validate();
        Check(true, "defaults pass the rules");
        string path = NewDatabasePath();
        Check(await ReadFromDiskAsync(path) == Settings.Defaults, "an empty database loads as Defaults");
        Check(Custom != Settings.Defaults, "the custom fixture differs from Defaults");
        Custom.Validate();
        Check(true, "the custom fixture passes the rules");
    }

    // Failure 1: a database written by the current app loads into different values than its
    // getters return.
    static async Task OldDatabasesLoadLikeTheOldGetters()
    {
        // Fresh install: the old app creates its default rows.
        OldApp.Delete();
        var old = await OldApp.OpenAsync();
        var expected = await OldApp.ReadAsync(old);
        await old.CloseAsync();
        Check(await ReadFromDiskAsync(OldApp.DatabasePath) == expected, "fresh old database");

        // Every setting changed through the old setters.
        OldApp.Delete();
        old = await OldApp.OpenAsync();
        await old.SetDebugIpOverrideAsync("10.12.34.2");
        await old.SetAllowedPoseResetTimeoutMsAsync(250);
        await old.SetEnableAutoStartOnBootAsync(false);
        await old.SetEnablePassthroughStreamAsync(true);
        await old.SetPassthroughStreamModeAsync(new Rows.StreamMode(640, 480, 30, 60));
        await old.SetEnableHighQualityStreamsAsync(true);
        await old.SetCameraOrientationAsync(CameraOrientation.LEFT);
        await old.SetPreviewScaleAsync(2);
        await old.SetEnableAprilTagDetectorAsync(false);
        await old.SetAprilTagDetectorModeAsnyc(
            new Rows.AprilTagDetectorMode(
                Rows.AprilTagDetectorMode.DetectionMode.TRADITIONAL,
                1280,
                960,
                60,
                new[] { 3, 7, 1 },
                5.5,
                2
            )
        );
        await old.SetAprilTagFieldLayoutFileAsync("custom-field.json");
        await old.SetAprilTagConfidencePresetAsync(2);
        await old.SetAprilTagNoiseScaleAsync(1.5);
        await old.SetAprilTagDetectorBackendAsync(Rows.TagDetectorBackend.APRILTAG);
        await old.SetRobotToQuestAsync(new Rows.RobotToQuest(0.1, -0.2, 0.3, 5, -10, 90));
        await old.SetEnableDebugLoggingAsync(true);
        expected = await OldApp.ReadAsync(old);
        await old.CloseAsync();
        Check(expected == Custom, "the old setters produce the custom fixture");
        Check(await ReadFromDiskAsync(OldApp.DatabasePath) == expected, "customized old database");

        // Switching back from the IP override to a team number.
        old = await OldApp.OpenAsync();
        await old.SetTeamNumberAsync(1234);
        expected = await OldApp.ReadAsync(old);
        await old.CloseAsync();
        var loaded = await ReadFromDiskAsync(OldApp.DatabasePath);
        Check(loaded.Robot == new RobotTarget.Team(1234), "team number after an IP override");
        Check(loaded == expected, "old database after switching to a team number");
    }

    // Failure 8: settings saved by the new store read back differently in a downgraded app.
    static async Task SavedSettingsReadBackInTheOldApp()
    {
        OldApp.Delete();
        var store = await LoadAsync(OldApp.DatabasePath);
        await store.UpdateAsync(_ => Custom);
        await store.CloseAsync();
        var old = await OldApp.OpenAsync();
        Check(await OldApp.ReadAsync(old) == Custom, "old app reads the custom fixture");
        Check(await old.GetTeamNumberAsync() == -1, "old app sees team -1 with an IP override");
        await old.CloseAsync();

        store = await LoadAsync(OldApp.DatabasePath);
        await store.UpdateAsync(s => s with { Robot = new RobotTarget.Team(5152) });
        await store.CloseAsync();
        old = await OldApp.OpenAsync();
        Check(await old.GetTeamNumberAsync() == 5152, "old app reads the team number");
        Check(await old.GetDebugIpOverrideAsync() == "", "old app sees the IP override cleared");
        var mode = await old.GetAprilTagDetectorModeAsync();
        Check(
            mode.Mode == Rows.AprilTagDetectorMode.DetectionMode.TRADITIONAL,
            "old app reads the traditional detection mode"
        );
        await old.CloseAsync();
    }

    // Failure 9: a stored value the app cannot run (from an old build, a bad upload, or the
    // unimplemented anchor mode) loads as-is and breaks startup or blocks every later update.
    static async Task UnusableStoredValuesLoadAsValidSettings()
    {
        OldApp.Delete();
        // Open once so the old app creates its tables, then store values it never wrote.
        var old = await OldApp.OpenAsync();
        await old.CloseAsync();
        var db = new SQLiteConnection(OldApp.DatabasePath);
        db.InsertOrReplace(new Rows.Network { ID = 1, TeamNumber = -1, DebugIpOverride = "" });
        var camera = new Rows.Camera { ID = 1 };
        camera.Orientation = 9;
        camera.PreviewScale = 0;
        db.InsertOrReplace(camera);
        var tags = new Rows.AprilTag { ID = 1 };
        tags.AprilTagDetectorMode = 1;
        tags.AprilTagDetectorWidth = 0;
        tags.AprilTagDetectorBackend = 7;
        tags.AprilTagDetectorMinimumNumberOfTags = 9;
        tags.AprilTagConfidencePreset = 12;
        tags.AprilTagNoiseScale = 5;
        tags.AprilTagFieldLayoutFile = "";
        db.InsertOrReplace(tags);
        db.InsertOrReplace(new Rows.RobotMount { ID = 1, RobotToQuestXMeters = 50 });
        db.Close();

        old = await OldApp.OpenAsync();
        var oldView = await OldApp.ReadAsync(old);
        await old.CloseAsync();

        Settings loaded = await ReadFromDiskAsync(OldApp.DatabasePath);
        loaded.Validate();
        Check(true, "unusable stored values load as valid settings");
        var defaults = Settings.Defaults;
        Check(loaded.Robot == defaults.Robot, "a team of -1 without an IP falls back to the default");
        Check(loaded.Stream.Orientation == oldView.Stream.Orientation, "orientation falls back as before");
        Check(loaded.Stream.PreviewScale == oldView.Stream.PreviewScale, "preview scale falls back as before");
        Check(loaded.Detector.Backend == oldView.Detector.Backend, "backend falls back as before");
        Check(
            loaded.Detector.Mode.Width == defaults.Detector.Mode.Width
                && loaded.Detector.Mode.Height == defaults.Detector.Mode.Height
                && loaded.Detector.Mode.Framerate == defaults.Detector.Mode.Framerate,
            "a zero detection size falls back to the default mode"
        );
        Check(
            loaded.Detector.Mode.MinimumNumberOfTags == defaults.Detector.Mode.MinimumNumberOfTags,
            "minimum tags falls back"
        );
        Check(
            loaded.Detector.LegacyConfidencePreset == defaults.Detector.LegacyConfidencePreset
                && loaded.Detector.LegacyNoiseScale == defaults.Detector.LegacyNoiseScale,
            "legacy fusion values fall back"
        );
        Check(
            loaded.Detector.FieldLayoutFile == defaults.Detector.FieldLayoutFile,
            "an empty field layout falls back to the default"
        );
        Check(loaded.RobotToQuest.Equals(defaults.RobotToQuest), "an out-of-range mount falls back");

        // The anchor mode is never written back.
        var store = await LoadAsync(OldApp.DatabasePath);
        await store.UpdateAsync(s => s with { DebugLogging = true });
        await store.CloseAsync();
        db = new SQLiteConnection(OldApp.DatabasePath);
        Check(db.Find<Rows.AprilTag>(1).AprilTagDetectorMode == 0, "saving writes the traditional mode");
        db.Close();
    }

    // Failure: a rule disagrees with what the web API or the old setters accepted.
    static void RulesRejectWhatTheAppCannotUse()
    {
        var s = Settings.Defaults;
        var invalid = new (string What, Settings Value, string Message)[]
        {
            ("team 0", s with { Robot = new RobotTarget.Team(0) }, "Team number"),
            ("team 25600", s with { Robot = new RobotTarget.Team(25600) }, "Team number"),
            ("empty IP", s with { Robot = new RobotTarget.Address("") }, "IPv4"),
            ("three-part IP", s with { Robot = new RobotTarget.Address("10.0.0") }, "IPv4"),
            ("IP part over 255", s with { Robot = new RobotTarget.Address("256.1.1.1") }, "IPv4"),
            ("orientation 4", s with { Stream = s.Stream with { Orientation = (CameraOrientation)4 } }, "Camera orientation 4"),
            ("preview scale 3", s with { Stream = s.Stream with { PreviewScale = 3 } }, "Preview scale 3"),
            ("detector width 0", s with { Detector = s.Detector with { Mode = s.Detector.Mode with { Width = 0 } } }, "Detection mode"),
            ("detector fps 0", s with { Detector = s.Detector with { Mode = s.Detector.Mode with { Framerate = 0 } } }, "Detection mode"),
            ("minimum tags 5", s with { Detector = s.Detector with { Mode = s.Detector.Mode with { MinimumNumberOfTags = 5 } } }, "minimumNumberOfTags=5"),
            ("backend 2", s with { Detector = s.Detector with { Backend = (Rows.TagDetectorBackend)2 } }, "detector=2"),
            ("empty field layout", s with { Detector = s.Detector with { FieldLayoutFile = "" } }, "field layout"),
            ("preset -1", s with { Detector = s.Detector with { LegacyConfidencePreset = -1 } }, "confidencePreset=-1"),
            ("preset 4", s with { Detector = s.Detector with { LegacyConfidencePreset = 4 } }, "confidencePreset=4"),
            ("noise 0.49", s with { Detector = s.Detector with { LegacyNoiseScale = 0.49 } }, "noiseScale="),
            ("noise 2.01", s with { Detector = s.Detector with { LegacyNoiseScale = 2.01 } }, "noiseScale="),
            ("noise NaN", s with { Detector = s.Detector with { LegacyNoiseScale = double.NaN } }, "noiseScale="),
            ("noise infinite", s with { Detector = s.Detector with { LegacyNoiseScale = double.PositiveInfinity } }, "noiseScale="),
            ("mount x 2.5 m", s with { RobotToQuest = new Rows.RobotToQuest(2.5, 0, 0, 0, 0, 0) }, "translation"),
            ("mount roll 181", s with { RobotToQuest = new Rows.RobotToQuest(0, 0, 0, 181, 0, 0) }, "angles"),
        };
        foreach (var (what, value, message) in invalid)
        {
            SettingsRejected? rejected = null;
            try
            {
                value.Validate();
            }
            catch (SettingsRejected e)
            {
                rejected = e;
            }
            Check(rejected != null, $"{what} is rejected");
            Check(rejected!.Message.Contains(message), $"{what} names the rule: {rejected.Message}");
        }

        var valid = new (string What, Settings Value)[]
        {
            ("team 1", s with { Robot = new RobotTarget.Team(1) }),
            ("team 25599", s with { Robot = new RobotTarget.Team(25599) }),
            ("IP 0.0.0.0", s with { Robot = new RobotTarget.Address("0.0.0.0") }),
            ("preview scale 8", s with { Stream = s.Stream with { PreviewScale = 8 } }),
            ("orientation right", s with { Stream = s.Stream with { Orientation = CameraOrientation.RIGHT } }),
            ("preset 0", s with { Detector = s.Detector with { LegacyConfidencePreset = 0 } }),
            ("preset 3", s with { Detector = s.Detector with { LegacyConfidencePreset = 3 } }),
            ("noise 0.5", s with { Detector = s.Detector with { LegacyNoiseScale = 0.5 } }),
            ("noise 2.0", s with { Detector = s.Detector with { LegacyNoiseScale = 2.0 } }),
            ("mount at the limits", s with { RobotToQuest = new Rows.RobotToQuest(2, -2, 2, 180, -180, 180) }),
        };
        foreach (var (what, value) in valid)
        {
            value.Validate();
            Check(true, $"{what} is accepted");
        }
    }

    // Failure 2 and 3: an invalid update, or one that throws partway, saves part of itself or
    // raises an event.
    static async Task RejectedUpdatesSaveNothing()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        await store.UpdateAsync(_ => Custom);
        int events = 0;
        store.Changed += (_, _) => events++;

        // A valid stream change and an invalid preview scale in one update.
        var rejected = await RejectionAsync(() =>
            store.UpdateAsync(s =>
                s with
                {
                    Stream = s.Stream with { Mode = new Rows.StreamMode(320, 240, 15, 50), PreviewScale = 3 },
                }
            )
        );
        Check(rejected != null && rejected.Message.Contains("Preview scale 3"), "the update is rejected");
        Check(store.Current == Custom, "Current is unchanged");
        Check(events == 0, "no event");
        await store.CloseAsync();
        Check(await ReadFromDiskAsync(path) == Custom, "nothing reached the disk");

        // A rejection thrown by the change itself, as callers do for runtime checks.
        store = await LoadAsync(path);
        rejected = await RejectionAsync(() =>
            store.UpdateAsync(_ =>
                throw new SettingsRejected("Resolution 1x1 @ 1fps is not supported on this camera.")
            )
        );
        Check(rejected?.Message == "Resolution 1x1 @ 1fps is not supported on this camera.", "the change's rejection reaches the caller");
        Check(store.Current == Custom, "Current is unchanged after the change rejects");
        await store.CloseAsync();
        Check(await ReadFromDiskAsync(path) == Custom, "nothing reached the disk after the change rejects");
    }

    static async Task ThrowingChangesSaveNothing()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        int events = 0;
        store.Changed += (_, _) => events++;
        Exception? thrown = null;
        try
        {
            await store.UpdateAsync(_ => throw new InvalidOperationException("boom"));
        }
        catch (InvalidOperationException e)
        {
            thrown = e;
        }
        Check(thrown?.Message == "boom", "the change's exception reaches the caller");
        Check(store.Current == Settings.Defaults && events == 0, "nothing changed");

        // The store still works after a failed update.
        await store.UpdateAsync(s => s with { DebugLogging = true });
        Check(store.Current.DebugLogging && events == 1, "the next update applies");
        await store.CloseAsync();
        Check((await ReadFromDiskAsync(path)).DebugLogging, "the next update is saved");
    }

    // Failure 4: two updates at once each read the old row and the second write drops the first.
    static async Task ConcurrentUpdatesAllSurvive()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        int startTimeout = store.Current.AllowedPoseResetTimeoutMs;
        double startDistance = store.Current.Detector.Mode.MaxDistance;
        const int n = 25;
        var tasks = new List<Task>();
        for (int i = 0; i < n; i++)
        {
            tasks.Add(Task.Run(() => store.UpdateAsync(s => s with { AllowedPoseResetTimeoutMs = s.AllowedPoseResetTimeoutMs + 1 })));
            tasks.Add(
                Task.Run(() =>
                    store.UpdateAsync(s =>
                        s with
                        {
                            Detector = s.Detector with { Mode = s.Detector.Mode with { MaxDistance = s.Detector.Mode.MaxDistance + 1 } },
                        }
                    )
                )
            );
        }
        await Task.WhenAll(tasks);
        Check(store.Current.AllowedPoseResetTimeoutMs == startTimeout + n, "every timeout increment applied");
        Check(store.Current.Detector.Mode.MaxDistance == startDistance + n, "every distance increment applied");
        var expected = store.Current;
        await store.CloseAsync();
        Check(await ReadFromDiskAsync(path) == expected, "the disk holds every increment");
    }

    // Failure 5: an update that changes nothing restarts subscribers (a camera bounce, an
    // overlay clear) or rewrites the file.
    static async Task UnchangedUpdatesRaiseNothing()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        await store.UpdateAsync(_ => Custom);
        int events = 0;
        store.Changed += (_, _) => events++;
        await store.UpdateAsync(s => s);
        await store.UpdateAsync(s => s with { Stream = s.Stream with { } });
        await store.UpdateAsync(s =>
            s with
            {
                Detector = s.Detector with
                {
                    Mode = s.Detector.Mode with { IgnoredIds = s.Detector.Mode.IgnoredIds.ToArray() },
                },
            }
        );
        await store.UpdateAsync(s => s with { RobotToQuest = new Rows.RobotToQuest(0.1, -0.2, 0.3, 5, -10, 90) });
        Check(events == 0, "equal snapshots raise no event");

        await store.UpdateAsync(s =>
            s with { Detector = s.Detector with { Mode = s.Detector.Mode with { IgnoredIds = new[] { 3, 7 } } } }
        );
        Check(events == 1, "a changed ignore list raises an event");
        await store.CloseAsync();
    }

    // Failure 6: subscribers cannot tell what changed, or see the initial values twice or never.
    static async Task ChangedCarriesPreviousAndCurrent()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        var seen = new List<(Settings? Previous, Settings Current)>();
        store.Changed += (previous, current) => seen.Add((previous, current));
        Check(seen.Count == 0, "loading raises nothing");

        store.PublishInitial();
        Check(seen.Count == 1 && seen[0].Previous == null && ReferenceEquals(seen[0].Current, store.Current), "PublishInitial raises (null, Current) once");

        var initial = store.Current;
        await store.UpdateAsync(s => s with { AutoStartOnBoot = false });
        var first = store.Current;
        await store.UpdateAsync(s => s with { Robot = new RobotTarget.Team(254) });
        Check(seen.Count == 3, "one event per change");
        Check(ReferenceEquals(seen[1].Previous, initial) && ReferenceEquals(seen[1].Current, first), "first change pairs initial with first");
        Check(ReferenceEquals(seen[2].Previous, first) && ReferenceEquals(seen[2].Current, store.Current), "second change chains from the first");
        Check(!first.AutoStartOnBoot && store.Current.Robot == new RobotTarget.Team(254), "values applied");
        await store.CloseAsync();
    }

    // Failure: Changed runs on a worker thread, where Unity subscribers must not run.
    static async Task ChangedRunsOnTheLoadingContext()
    {
        using var main = new SingleThreadContext();
        string path = NewDatabasePath();
        var store = new SettingsStore(path);
        await main.RunAsync(() => store.LoadAsync());

        var threads = new ConcurrentQueue<int>();
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        store.Changed += (_, _) =>
        {
            threads.Enqueue(Environment.CurrentManagedThreadId);
            done.TrySetResult(true);
        };
        await Task.Run(() => store.UpdateAsync(s => s with { DebugLogging = true }));
        await Task.WhenAny(done.Task, Task.Delay(5000));
        Check(threads.Count == 1, "one event from a worker-thread update");
        Check(threads.All(t => t == main.ThreadId), "the event ran on the thread that loaded the store");
        await store.CloseAsync();
    }

    // Failure 7: reset leaves a setting behind, such as the IP override.
    static async Task ResetRestoresDefaults()
    {
        OldApp.Delete();
        var store = await LoadAsync(OldApp.DatabasePath);
        await store.UpdateAsync(_ => Custom);
        await store.UpdateAsync(_ => Settings.Defaults);
        Check(store.Current == Settings.Defaults, "reset returns Defaults");
        await store.CloseAsync();
        var old = await OldApp.OpenAsync();
        Check(await old.GetDebugIpOverrideAsync() == "", "reset clears the IP override on disk");
        Check(await OldApp.ReadAsync(old) == Settings.Defaults, "the old app reads defaults after reset");
        await old.CloseAsync();
    }

    /// <summary>Runs posted work on one dedicated thread, like Unity's main thread.</summary>
    sealed class SingleThreadContext : SynchronizationContext, IDisposable
    {
        readonly BlockingCollection<(SendOrPostCallback, object?)> queue = new();
        readonly Thread thread;
        public int ThreadId => thread.ManagedThreadId;

        public SingleThreadContext()
        {
            thread = new Thread(() =>
            {
                SetSynchronizationContext(this);
                foreach (var (callback, state) in queue.GetConsumingEnumerable())
                    callback(state);
            })
            {
                IsBackground = true,
            };
            thread.Start();
        }

        public override void Post(SendOrPostCallback d, object? state) => queue.Add((d, state));

        public Task RunAsync(Func<Task> work)
        {
            var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Post(
                async _ =>
                {
                    try
                    {
                        await work();
                        result.SetResult(true);
                    }
                    catch (Exception e)
                    {
                        result.SetException(e);
                    }
                },
                null
            );
            return result.Task;
        }

        public void Dispose() => queue.CompleteAdding();
    }
}
