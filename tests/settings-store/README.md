# Settings store checks

Run `dotnet run --project tests/settings-store/SettingsStoreChecks.csproj` from the repository root (.NET 8+).

Builds the production `SettingsStore` and `Settings` through `tests/portable` and runs them against real SQLite files in a temp directory. It also compiles the app's previous `ConfigManager` (with a one-line `Application.persistentDataPath` stand-in), so both versions read and write the same file.

The checks were written from this list of ways the store could fail:

1. A database written by the previous app loads into different values than its getters return. Covered for a fresh install, every setting changed, and a switch from an IP override back to a team number.
2. A rejected update saves part of itself or raises an event.
3. An update whose change throws saves anything.
4. Two updates at once both read the old row, and the second write drops the first.
5. An update that changes nothing raises an event (a camera bounce, an overlay clear).
6. Subscribers cannot tell what changed, or see the initial values twice or never.
7. Reset leaves a setting behind, such as the IP override.
8. Settings saved by the new store read back differently in a downgraded app.
9. A stored value the app cannot run (preview scale 0, orientation 9, detection size 0, the unimplemented anchor mode, an out-of-range mount) loads as-is and breaks startup or blocks every later update.

It also checks that each rule rejects what the web API or the old setters rejected, with the same message, and that `Changed` runs on the thread that loaded the store.

These checks do not run Unity, IL2CPP, or the Android SQLite build.
