namespace Trivium.Routing;

/// <summary>
/// A route that matches text: a template of literal segments and <c>{name}</c> captures. The derived type fixes the
/// update kind and therefore the separator its template uses.
/// </summary>
public abstract class TemplateRoute : Route
{
    private protected TemplateRoute(string text, bool ignoreCase, bool isColonSeparated)
    {
        ArgumentNullException.ThrowIfNull(text);

        Pattern = RoutePattern.Create(text, ignoreCase, isColonSeparated);
    }

    /// <summary>Gets the authored template.</summary>
    public string Text => Pattern.Text;

    /// <summary>Gets a value indicating whether text matching ignores case.</summary>
    public bool IgnoreCase => Pattern.IgnoreCase;

    /// <summary>Gets the capture names in template order.</summary>
    public IReadOnlyList<string> Parameters => Pattern.Parameters;

    internal RoutePattern Pattern { get; }
}
