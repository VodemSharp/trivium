namespace Trivium.Hosting.Commands;

/// <summary>
/// Resolves a localized command description while the generated manifest is synchronized. Register an implementation in
/// the application container to provide descriptions from any storage; when none is registered, or when the resolver
/// returns <see langword="null"/> or whitespace, synchronization falls back to the declared description for the command.
/// </summary>
public interface ICommandDescriptionLocalizer
{
    /// <summary>Resolves the description for one command and language.</summary>
    /// <param name="command">The command name without the leading slash.</param>
    /// <param name="languageCode">
    /// The two-letter ISO 639-1 language code, or <see langword="null"/> for the default language.
    /// </param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The localized description, or <see langword="null"/> when the resolver has no translation and synchronization
    /// should use the declared description.
    /// </returns>
    ValueTask<string?> ResolveDescriptionAsync(string command, string? languageCode, CancellationToken ct);
}
