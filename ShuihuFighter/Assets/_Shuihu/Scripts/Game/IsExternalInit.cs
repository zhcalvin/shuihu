#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    /// <summary>Enables C# 9 records / init-only setters on Unity's .NET profile.</summary>
    internal static class IsExternalInit
    {
    }
}
#endif
