using System.Xml.Linq;
using Trivium.Tests.Infrastructure;

namespace Trivium.Tests;

public sealed class ArchitectureTests
{
    private static readonly string[] _databasePackagePrefixes =
    [
        "Dapper",
        "dbup-",
        "Microsoft.EntityFrameworkCore",
        "Npgsql",
        "StackExchange.Redis"
    ];

    [Fact]
    public void Core_HasNoTriviumOrHostingDependencies()
    {
        // Arrange
        const string project = "src/Trivium/Trivium.csproj";

        // Assert
        Assert.Empty(ProjectReferences(project));
        Assert.Equal(
            ["Microsoft.Extensions.DependencyInjection.Abstractions", "Telegram.Bot"],
            PackageReferences(project));

        Assert.DoesNotContain("Microsoft.Extensions.Hosting", PackageReferences(project));
        Assert.DoesNotContain("Microsoft.AspNetCore.App", FrameworkReferences(project));
    }

    [Fact]
    public void Hosting_DependsOnCoreOnly()
    {
        // Arrange
        var references = ProjectReferences("src/Trivium.Hosting/Trivium.Hosting.csproj");

        // Assert
        Assert.Equal(["Trivium"], references);
    }

    [Fact]
    public void AspNetCore_DependsOnHostingOnly()
    {
        // Arrange
        const string project = "src/Trivium.AspNetCore/Trivium.AspNetCore.csproj";

        // Assert
        Assert.Equal(["Trivium.Hosting"], ProjectReferences(project));
        Assert.DoesNotContain("Npgsql", PackageReferences(project));
        Assert.DoesNotContain("Dapper", PackageReferences(project));
        Assert.DoesNotContain("StackExchange.Redis", PackageReferences(project));
    }

    [Fact]
    public void Deduplication_DependsOnHostingOnly()
    {
        // Arrange
        const string project = "src/Trivium.Deduplication/Trivium.Deduplication.csproj";

        // Assert
        Assert.Equal(["Trivium.Hosting"], ProjectReferences(project));
        Assert.DoesNotContain("StackExchange.Redis", PackageReferences(project));
        Assert.DoesNotContain("Npgsql", PackageReferences(project));
    }

    [Fact]
    public void RateLimiting_DependsOnHostingOnly()
    {
        // Arrange
        const string project = "src/Trivium.RateLimiting/Trivium.RateLimiting.csproj";

        // Assert
        Assert.Equal(["Trivium.Hosting"], ProjectReferences(project));
        Assert.DoesNotContain("StackExchange.Redis", PackageReferences(project));
        Assert.DoesNotContain("Npgsql", PackageReferences(project));
    }

    [Fact]
    public void OpenTelemetry_DependsOnCoreOnly()
    {
        // Arrange
        var references = ProjectReferences("src/Trivium.OpenTelemetry/Trivium.OpenTelemetry.csproj");

        // Assert
        Assert.Equal(["Trivium"], references);
    }

    [Fact]
    public void FrameworkProjects_ReferenceNoDatabaseDriver()
    {
        // Act
        var violations = FrameworkProjects()
            .SelectMany(project => PackageReferences(project)
                .Where(package => _databasePackagePrefixes
                    .Any(prefix => package.StartsWith(prefix, StringComparison.Ordinal)))
                .Select(package => $"{project} -> {package}"));

        // Assert
        Assert.Empty(violations);
    }

    [Fact]
    public void Generators_DependOnRoslynOnly()
    {
        // Arrange
        const string project = "src/Trivium.Generators/Trivium.Generators.csproj";

        // Assert
        Assert.Empty(ProjectReferences(project));
        Assert.Equal(["Microsoft.CodeAnalysis.CSharp"], PackageReferences(project));
    }

    [Theory]
    [InlineData("src")]
    [InlineData("samples")]
    public void Sources_DoNotSuppressReSharperInspections(string rootDirectory)
    {
        // Arrange
        var root = RepositoryRootResolver.Resolve();
        var violations = new List<string>();
        var sources = Directory
            .EnumerateFiles(Path.Combine(root, rootDirectory), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/obj/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

        foreach (var source in sources)
        {
            var lines = File.ReadAllLines(Path.Combine(root, source));

            for (var index = 0; index < lines.Length; index++)
            {
                if (lines[index].Contains("ReSharper disable", StringComparison.Ordinal))
                {
                    violations.Add($"{source}:{index + 1}");
                }
            }
        }

        // Assert
        Assert.Empty(violations);
    }

    /// <summary>
    /// Every framework project under <c>src</c> ships to consumers. Samples orchestrate containers and may reference
    /// hosting integrations; the template content is application code generated for consumers, not a framework
    /// project, so its optional PostgreSQL scaffold may reference a database driver. The framework itself never touches
    /// a database.
    /// </summary>
    private static IEnumerable<string> FrameworkProjects()
    {
        var root = RepositoryRootResolver.Resolve();

        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Where(path => !path.Contains("/obj/", StringComparison.Ordinal))
            .Where(path => !path.StartsWith("src/Trivium.Templates/content/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
    }

    private static string[] ProjectReferences(string project)
    {
        var document = Load(project);

        // A reference with ReferenceOutputAssembly=false is a build-order edge (a packaging dependency), not a
        // compile or runtime dependency, so it does not change the dependency direction this test guards.
        return [.. document.Descendants("ProjectReference")
            .Where(static element => !string.Equals(
                (string?)element.Attribute("ReferenceOutputAssembly"),
                "false",
                StringComparison.OrdinalIgnoreCase))
            .Select(element => (string?)element.Attribute("Include"))
            .OfType<string>()
            .Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/')))];
    }

    private static string[] PackageReferences(string project)
    {
        var document = Load(project);

        return [.. document.Descendants("PackageReference")
            .Select(element => (string?)element.Attribute("Include"))
            .OfType<string>()];
    }

    private static string[] FrameworkReferences(string project)
    {
        var document = Load(project);

        return [.. document.Descendants("FrameworkReference")
            .Select(element => (string?)element.Attribute("Include"))
            .OfType<string>()];
    }

    private static XDocument Load(string project)
    {
        var path = Path.Combine(RepositoryRootResolver.Resolve(), project.Replace('/', Path.DirectorySeparatorChar));

        return XDocument.Load(path);
    }
}
