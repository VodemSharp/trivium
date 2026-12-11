namespace Trivium.Hosting.Configuration;

/// <summary>Controls how the generated command catalog is synchronized with Telegram at startup.</summary>
public enum CommandSyncMode
{
    /// <summary>Do not synchronize; the default, so the framework never overwrites manual configuration.</summary>
    None = 0,

    /// <summary>Add catalog commands that are missing and leave every existing command untouched.</summary>
    MissingOnly,

    /// <summary>Replace the command list of each scope with the generated catalog, deleting manual commands.</summary>
    Replace
}
