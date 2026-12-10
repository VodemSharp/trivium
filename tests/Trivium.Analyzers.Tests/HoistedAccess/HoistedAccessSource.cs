namespace Trivium.Analyzers.Tests.HoistedAccess;

/// <summary>The box factory every HoistedAccess scenario compiles against.</summary>
internal static class HoistedAccessSource
{
    private const string Declarations = """
        internal sealed class Box
        {
            public int Count;

            public int Value { get; set; }

            public int[] Items { get; } = new int[1];
        }

        internal static class Factory
        {
            internal static Box Create()
            {
                return new Box();
            }

            internal static int[] Array()
            {
                return new int[1];
            }
        }
        """;

    internal static string Create(string body)
    {
        return AnalyzerSource.Create(body, Declarations);
    }
}
