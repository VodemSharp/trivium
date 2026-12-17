namespace Trivium.Generators.Handlers;

/// <summary>The template metadata a route attribute carries: its text and case handling.</summary>
internal sealed class TemplateMetadata : IEquatable<TemplateMetadata>
{
    internal string Text { get; }
    internal bool IgnoreCase { get; }

    internal TemplateMetadata(string text, bool ignoreCase)
    {
        Text = text;
        IgnoreCase = ignoreCase;
    }

    public bool Equals(TemplateMetadata? other)
    {
        return other is not null
            && string.Equals(Text, other.Text, StringComparison.Ordinal)
            && IgnoreCase == other.IgnoreCase;
    }

    public override bool Equals(object? obj)
    {
        return obj is TemplateMetadata other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(Text);

        return (hash * 397) ^ (IgnoreCase ? 1 : 0);
    }
}
