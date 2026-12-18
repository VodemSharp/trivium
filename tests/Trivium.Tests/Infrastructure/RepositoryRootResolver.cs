namespace Trivium.Tests.Infrastructure;

/// <summary>Resolves the repository root shared by tests that read repository files.</summary>
internal static class RepositoryRootResolver
{
    internal static string Resolve()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Trivium.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
               ?? throw new InvalidOperationException("Could not locate the repository root.");
    }
}
