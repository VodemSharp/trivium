namespace Trivium.Routing;

/// <summary>What one route produced while matching: whether it was exact, the captures and the leftover text.</summary>
/// <param name="Exact">Whether the template compared every segment and captured nothing.</param>
/// <param name="Captures">The captured values in template order.</param>
/// <param name="Arguments">The text left after the template, trimmed; always empty for colon-separated routes.</param>
internal readonly record struct RouteTemplateMatch(bool Exact, string[] Captures, string Arguments);
