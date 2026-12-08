namespace Trivium.Routing;

/// <summary>
/// A route that matches text: a template of literal segments and <c>{name}</c> captures. The derived type fixes the
/// update kind and therefore the separator its template uses.
/// </summary>
public abstract class TemplateRoute : Route
{
    private readonly RoutePattern _pattern;

    private protected TemplateRoute(string text, bool ignoreCase, bool isColonSeparated)
    {
        ArgumentNullException.ThrowIfNull(text);

        _pattern = RoutePattern.Create(text, ignoreCase, isColonSeparated);
    }

    /// <summary>Gets the authored template.</summary>
    public string Text => _pattern.Text;

    /// <summary>Gets a value indicating whether text matching ignores case.</summary>
    public bool IgnoreCase => _pattern.IgnoreCase;

    /// <summary>Gets the capture names in template order.</summary>
    public IReadOnlyList<string> Parameters => _pattern.Parameters;

    internal override RoutePattern Pattern => _pattern;
}
