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

static partial class Program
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
        try
        {
            await DefaultsAreAnEmptyDatabase();
            await OldDatabasesLoadUnchanged();
            await SavedRowsMatchTheOldApp();
            await UnusableStoredValuesLoadAsValidSettings();
            RulesRejectWhatTheAppCannotUse();
            await RejectedUpdatesSaveNothing();
            await ThrowingChangesSaveNothing();
            await ConcurrentUpdatesAllSurvive();
            await UnchangedUpdatesRaiseNothing();
            await ChangedCarriesPreviousAndCurrent();
            await ChangedRunsOnTheLoadingContext();
            await ResetRestoresDefaults();
            await ConfigApiChecks();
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

    // Failure 1: a database written by the previous app loads into different values than its
    // getters returned.
    static async Task OldDatabasesLoadUnchanged()
    {
        // Fresh install: the previous app created default rows.
        string path = NewDatabasePath();
        new OldRows().Write(path);
        Check(await ReadFromDiskAsync(path) == Settings.Defaults, "default rows load as Defaults");

        // Every setting changed, with an IP override.
        path = NewDatabasePath();
        OldRows.Custom().Write(path);
        Check(await ReadFromDiskAsync(path) == Custom, "customized rows load as the custom fixture");

        // A team number in use: the previous app blanked the override.
        var rows = OldRows.Custom();
        rows.Network.TeamNumber = 1234;
        rows.Network.DebugIpOverride = "";
        path = NewDatabasePath();
        rows.Write(path);
        Check(
            (await ReadFromDiskAsync(path)).Robot == new RobotTarget.Team(1234),
            "a team number with no override loads as that team"
        );

        // Tables from before the app wrote any row.
        path = NewDatabasePath();
        OldRows.CreateTables(path);
        Check(await ReadFromDiskAsync(path) == Settings.Defaults, "empty tables load as Defaults");
    }

    // Failure 8: settings saved by the new store read back differently in a downgraded app.
    static async Task SavedRowsMatchTheOldApp()
    {
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        await store.UpdateAsync(_ => Custom);
        await store.CloseAsync();
        Check(OldRows.Read(path).Json == OldRows.Custom().Json, "saved rows are the previous app's rows");

        store = await LoadAsync(path);
        await store.UpdateAsync(s => s with { Robot = new RobotTarget.Team(5152) });
        await store.CloseAsync();
        var network = OldRows.Read(path).Network;
        Check(
            network.TeamNumber == 5152 && network.DebugIpOverride == "",
            "a team number is saved with the override blanked"
        );

        store = await LoadAsync(path);
        await store.UpdateAsync(_ => Settings.Defaults);
        await store.CloseAsync();
        Check(OldRows.Read(path).Json == new OldRows().Json, "defaults save as the default rows");
    }

    // Failure 9: a stored value the app cannot run (from an old build, a bad upload, or the
    // unimplemented anchor mode) loads as-is and breaks startup or blocks every later update.
    static async Task UnusableStoredValuesLoadAsValidSettings()
    {
        string path = NewDatabasePath();
        var rows = new OldRows();
        rows.Network.TeamNumber = -1;
        rows.Network.DebugIpOverride = "";
        rows.Camera.Orientation = 9;
        rows.Camera.PreviewScale = 0;
        rows.AprilTag.AprilTagDetectorMode = 1;
        rows.AprilTag.AprilTagDetectorWidth = 0;
        rows.AprilTag.AprilTagDetectorBackend = 7;
        rows.AprilTag.AprilTagDetectorMinimumNumberOfTags = 9;
        rows.AprilTag.AprilTagConfidencePreset = 12;
        rows.AprilTag.AprilTagNoiseScale = 5;
        rows.AprilTag.AprilTagFieldLayoutFile = "";
        rows.RobotMount.RobotToQuestXMeters = 50;
        rows.Write(path);

        Settings loaded = await ReadFromDiskAsync(path);
        loaded.Validate();
        Check(true, "unusable stored values load as valid settings");
        var defaults = Settings.Defaults;
        Check(loaded.Robot == defaults.Robot, "a team of -1 without an IP falls back to the default");
        // The previous app's getters made these three fallbacks too.
        Check(loaded.Stream.Orientation == CameraOrientation.NORMAL, "orientation falls back to normal");
        Check(loaded.Stream.PreviewScale == defaults.Stream.PreviewScale, "preview scale falls back");
        Check(loaded.Detector.Backend == Rows.TagDetectorBackend.NAPA, "backend falls back to Napa");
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
        var store = await LoadAsync(path);
        await store.UpdateAsync(s => s with { DebugLogging = true });
        await store.CloseAsync();
        Check(OldRows.Read(path).AprilTag.AprilTagDetectorMode == 0, "saving writes the traditional mode");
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
        string path = NewDatabasePath();
        var store = await LoadAsync(path);
        await store.UpdateAsync(_ => Custom);
        await store.UpdateAsync(_ => Settings.Defaults);
        Check(store.Current == Settings.Defaults, "reset returns Defaults");
        await store.CloseAsync();
        var rows = OldRows.Read(path);
        Check(rows.Network.DebugIpOverride == "" && rows.IgnoredIds.Length == 0, "reset clears the IP override and ignored tags on disk");
        Check(rows.Json == new OldRows().Json, "reset saves the default rows");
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
