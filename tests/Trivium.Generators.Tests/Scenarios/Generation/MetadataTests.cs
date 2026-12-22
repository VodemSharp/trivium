using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Generators.Handlers;
using Trivium.Routing;
using Trivium.Routing.Attributes;

namespace Trivium.Generators.Tests.Scenarios.Generation;

public sealed class MetadataTests
{
    private static readonly UpdateKind[] _routable =
    [
        .. Enum.GetValues<UpdateKind>().Where(static kind => kind != UpdateKind.Unknown)
    ];

    [Fact]
    public void GeneratorUpdateKind_MatchesTheKernel()
    {
        // Arrange
        var kernel = Enum.GetValues<Trivium.Updates.UpdateKind>();
        var generator = Enum.GetValues<UpdateKind>();

        // Assert
        Assert.Equal(kernel.Length, generator.Length);
        Assert.All(kernel, kind =>
        {
            var mirrored = (UpdateKind)(int)kind;

            Assert.Equal(kind.ToString(), mirrored.ToString());
        });
    }

    [Fact]
    public void PayloadMap_CoversEveryRoutableKind()
    {
        // Assert
        Assert.All(_routable, kind => Assert.NotNull(kind.GetPayloadTypeName()));
    }

    [Fact]
    public void UpdatePropertyMap_MatchesTheTelegramUpdateProperties()
    {
        // Assert
        Assert.All(_routable, kind =>
        {
            var name = kind.GetUpdatePropertyName();

            Assert.Equal(kind.ToString(), name);
            Assert.NotNull(name);

            var property = typeof(Update).GetProperty(name);

            Assert.NotNull(property);
            Assert.Equal(kind.GetPayloadTypeName(), property.PropertyType.FullName);
        });
    }

    [Fact]
    public void CommandKinds_AreUserMessageKindsOnly()
    {
        // Assert
        Assert.All(
            _routable.Where(static kind => kind.IsCommandKind()),
            static kind => Assert.True(kind.IsMessageKind()));

        Assert.True(UpdateKind.Message.IsCommandKind());
        Assert.True(UpdateKind.EditedMessage.IsCommandKind());
        Assert.True(UpdateKind.BusinessMessage.IsCommandKind());
        Assert.True(UpdateKind.EditedBusinessMessage.IsCommandKind());
        Assert.False(UpdateKind.ChannelPost.IsCommandKind());
        Assert.False(UpdateKind.EditedChannelPost.IsCommandKind());
        Assert.False(UpdateKind.GuestMessage.IsCommandKind());
    }

    [Fact]
    public void AttributeMap_CoversEveryRoutableKindWithADistinctName()
    {
        // Act
        var names = _routable.Select(static kind => kind.GetAttributeName()).ToArray();

        // Assert
        Assert.All(names, Assert.NotNull);
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void CommandMetadataAttributeNames_MatchTheKernel()
    {
        // Assert
        Assert.Equal(
            HandlerModelFactory.CommandDescriptionAttribute,
            typeof(CommandDescriptionAttribute).FullName);

        Assert.Equal(HandlerModelFactory.CommandOrderAttribute, typeof(CommandOrderAttribute).FullName);
        Assert.Equal(HandlerModelFactory.CommandHiddenAttribute, typeof(CommandHiddenAttribute).FullName);
        Assert.Equal(HandlerModelFactory.CommandScopeAttribute, typeof(CommandScopeAttribute).FullName);
        Assert.Equal(HandlerModelFactory.CommandEphemeralAttribute, typeof(CommandEphemeralAttribute).FullName);
        Assert.Equal(nameof(CommandDescriptionAttribute.Language), HandlerModelFactory.LanguageName);
        Assert.Equal(nameof(TemplateHandlerAttribute.IgnoreCase), HandlerModelFactory.IgnoreCaseName);
    }

    [Fact]
    public void AttributeNames_ResolveInTheKernel()
    {
        // Arrange
        var assembly = typeof(UpdateHandlerAttribute).Assembly;

        // Assert
        Assert.NotNull(assembly.GetType(UpdateKindExtensions.UpdateHandlerAttribute));
        Assert.All(_routable, kind =>
        {
            var name = kind.GetAttributeName();

            Assert.NotNull(name);
            Assert.NotNull(assembly.GetType(name));
        });
    }

    [Fact]
    public void PayloadMap_MatchesTheKernel()
    {
        // Assert
        Assert.All(_routable, kind =>
        {
            var kernel = (Updates.UpdateKind)(int)kind;

            if (!Updates.UpdateKindExtensions.TryGetPayloadType(kernel, out var payload))
            {
                Assert.Fail($"No payload type for '{kind}'.");

                return;
            }

            Assert.Equal(payload.FullName, kind.GetPayloadTypeName());
        });
    }

    [Fact]
    public void UpdateHandlerAttributeName_MatchesTheKernel()
    {
        // Assert
        Assert.Equal(UpdateKindExtensions.UpdateHandlerAttribute, typeof(UpdateHandlerAttribute).FullName);
    }

    [Fact]
    public void ColonSeparatedTemplateKinds_AreCallbackAndWidgetQueries()
    {
        // Act
        var kinds = _routable
            .Where(static kind => kind.UsesColonSeparatedTemplate())
            .Select(static kind => (Updates.UpdateKind)(int)kind)
            .ToArray();

        // Assert
        Assert.Equal(
            [
                Updates.UpdateKind.CallbackQuery,
                Updates.UpdateKind.WidgetQuery,
                Updates.UpdateKind.SharedWidgetQuery
            ],
            kinds);
    }

    [Fact]
    public void BotAttributeName_MatchesTheKernel()
    {
        // Assert
        Assert.Equal(HandlerModelFactory.BotAttribute, typeof(BotAttribute).FullName);
    }

    [Fact]
    public void GuardInterfaceName_MatchesTheKernel()
    {
        // Assert
        Assert.Equal(HandlerModelFactory.GuardInterface, typeof(IUpdateGuard).FullName);
    }

    [Fact]
    public void BotControllerAttributeName_MatchesTheKernel()
    {
        // Assert
        Assert.Equal(ControllerModelFactory.BotControllerAttribute, typeof(BotControllerAttribute).FullName);
    }

    [Fact]
    public void ControllerLifetimeAttributeName_MatchesTheKernel()
    {
        // Assert
        Assert.Equal(ControllerModelFactory.ControllerLifetimeAttribute, typeof(ControllerLifetimeAttribute).FullName);
    }

    [Fact]
    public void ServiceLifetime_MatchesTheContainer()
    {
        // Assert
        Assert.Equal(
            (int)Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient,
            (int)ServiceLifetime.Transient);

        Assert.Equal(
            (int)Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
            (int)ServiceLifetime.Scoped);

        Assert.Equal(
            (int)Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
            (int)ServiceLifetime.Singleton);
    }

    [Fact]
    public void HandlerParameterTypeNames_MatchTheKernel()
    {
        // Assert
        Assert.Equal(HandlerModelFactory.ContextType, typeof(TriviumContext).FullName);
        Assert.Equal(HandlerModelFactory.CommandArgumentsType, typeof(CommandArguments).FullName);
    }
}
