namespace System.Runtime.CompilerServices
{
    // Records and init-only setters need this type. .NET Standard 2.1, which Unity targets,
    // does not define it, so the compiler uses this one.
    internal static class IsExternalInit { }
}
