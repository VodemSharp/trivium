using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Trivium.Analyzers.Tests.Scenarios.HoistedAccess;

public class HoistedAccessAnalyzerTests
{
    [Fact]
    public async Task MemberAccess_OnInvocation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Create().Value;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        var finding = Assert.Single(findings);

        Assert.Equal(HoistedAccessAnalyzer.DiagnosticId, finding.Id);
    }

    [Fact]
    public async Task MemberAccess_OnField_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Create().Count;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MemberAccess_OnObjectCreation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return new Box().Value;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MemberAccess_OnObjectInitializer_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return new Box { Value = 1 }.Value;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MemberAccess_OnArrayCreation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return new int[1].Length;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MemberAccess_WhenParenthesized_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return ((Factory.Create())).Value;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task ConditionalAccess_OnInvocation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Create()?.Value ?? 0;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task ConditionalMemberChain_OnInvocation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Create()?.Items.Length ?? 0;");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task ElementAccess_OnInvocation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Array()[0];");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task ElementAccess_OnArrayCreation_ReportsDiagnostic()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return new[] { 1 }[0];");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MethodAccess_OnInvocation_IsClean()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Create().ToString();");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task MethodAccess_OnObjectCreation_IsClean()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return new Box().ToString();");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task NameOf_IsClean()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return nameof(Factory.Create().Value);");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task AccessOnLocal_IsClean()
    {
        // Arrange
        var source = HoistedAccessSource.Create(
            "var box = Factory.Create(); var items = Factory.Array(); return box.Value + items[0];");

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    private static Task<ImmutableArray<Diagnostic>> GetFindingsAsync(string source)
    {
        return AnalyzerHarness.GetDiagnosticsAsync(source, new HoistedAccessAnalyzer());
    }
}
