namespace Trivium.Routing;

/// <summary>The values a template captured from one match, addressable by the parameter names in the route.</summary>
public sealed class RouteParameters
{
    private readonly string[] _names;
    private readonly string[] _values;

    private RouteParameters(string[] names, string[] values)
    {
        _names = names;
        _values = values;
    }

    /// <summary>Gets the parameters of a match that captured nothing.</summary>
    public static RouteParameters Empty { get; } = new([], []);

    /// <summary>Gets the number of captured values.</summary>
    public int Count => _values.Length;

    /// <summary>Gets the capture names in template order.</summary>
    public IReadOnlyList<string> Names => _names;

    internal static RouteParameters Create(string[] names, string[] values)
    {
        return values.Length == 0 ? Empty : new RouteParameters(names, values);
    }

    /// <summary>Tries to read a captured value by its parameter name.</summary>
    /// <param name="name">The name written in the route template.</param>
    /// <param name="value">The captured text when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the route captured a value under that name.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is <see langword="null"/>.</exception>
    public bool TryGet(string name, out string value)
    {
        ArgumentNullException.ThrowIfNull(name);

        var index = Array.IndexOf(_names, name);

        value = index < 0 ? string.Empty : _values[index];

        return index >= 0;
    }
}
