using Trivium.Exceptions;

namespace Trivium.Tests.Scenarios.Core.Exceptions;

public sealed class ExceptionTests
{
    [Fact]
    public void MalformedUpdateException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new MalformedUpdateException(),
            static message => new MalformedUpdateException(message),
            static (message, inner) => new MalformedUpdateException(message, inner));
    }

    [Fact]
    public void TriviumConfigurationException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumConfigurationException(),
            static message => new TriviumConfigurationException(message),
            static (message, inner) => new TriviumConfigurationException(message, inner));
    }

    [Fact]
    public void TriviumException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumException(),
            static message => new TriviumException(message),
            static (message, inner) => new TriviumException(message, inner));
    }

    [Fact]
    public void TriviumGuardException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumGuardException(),
            static message => new TriviumGuardException(message),
            static (message, inner) => new TriviumGuardException(message, inner));
    }

    [Fact]
    public void TriviumInvocationException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumInvocationException(),
            static message => new TriviumInvocationException(message),
            static (message, inner) => new TriviumInvocationException(message, inner));
    }

    [Fact]
    public void TriviumRateLimitException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumRateLimitException(),
            static message => new TriviumRateLimitException(message),
            static (message, inner) => new TriviumRateLimitException(message, inner),
            exactType: true);
    }

    [Fact]
    public void TriviumRoutingException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumRoutingException(),
            static message => new TriviumRoutingException(message),
            static (message, inner) => new TriviumRoutingException(message, inner));
    }

    private static void AssertStandardConstructors<TException>(
        Func<TException> create,
        Func<string, TException> createWithMessage,
        Func<string, Exception, TException> createWithInner,
        bool exactType = false)
        where TException : Exception
    {
        var exception = create();

        if (exactType)
        {
            Assert.IsType<TException>(exception);
        }
        else
        {
            Assert.IsAssignableFrom<Exception>(exception);
        }

        Assert.NotEmpty(exception.Message);

        var minimal = createWithMessage("custom");

        Assert.Equal("custom", minimal.Message);

        var inner = new InvalidOperationException("inner");
        var withInner = createWithInner("custom", inner);

        Assert.Equal("custom", withInner.Message);
        Assert.Same(inner, withInner.InnerException);
    }
}
