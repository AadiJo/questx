using System.Runtime.CompilerServices;

// QuestX.Portable is the Unity-free half of the app: it compiles under Unity (this folder's
// asmdef sets noEngineReferences) and as a plain .NET library (tests/portable). Members marked
// internal are internal to the app, so the Unity half (Unity/QuestX.asmdef) is a friend.
[assembly: InternalsVisibleTo("QuestX")]
