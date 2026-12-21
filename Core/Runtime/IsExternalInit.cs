// C# 9 records and init accessors need this type. netstandard2.1 (Unity's API level and the
// dotnet build's target) doesn't have it, so both compilers get it from here.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
