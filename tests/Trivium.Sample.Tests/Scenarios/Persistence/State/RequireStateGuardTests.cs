using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Sample.Postgres.Attributes;
using Trivium.Sample.Postgres.Enums;
using Trivium.Sample.Postgres.Persistence.Models;
using Trivium.Sample.Postgres.Persistence.Repositories;
using Trivium.Sample.Postgres.ValueObjects;
using Trivium.Testing.Builders;
using Trivium.Testing.Harness;
using Trivium.Updates;

namespace Trivium.Sample.Tests.Scenarios.Persistence.State;

[Collection(PersistenceCollectionDefinition.Name)]
public sealed class RequireStateGuardTests(PersistenceFixture fixture)
{
    [Fact]
    public async Task RequireState_DeniesUntilTheFlowExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, TimeProvider.System);
        var route = new MessageRoute(UpdateKind.Message, "/continue")
        {
            Guards = [new RequireStateAttribute(ConversationStateName.OnboardingName)]
        };

        var table = TriviumRouteTable.Create([route]);
        var invocations = 0;

        await using var host = new TriviumTestHostBuilder(table)
            .WithBotId(100)
            .ConfigureServices(services => services.AddSingleton(repository))
            .AddHandler(route, (_, _) =>
            {
                invocations++;

                return ValueTask.CompletedTask;
            })
            .Build();

        var update = UpdateBuilder.CreateMessage("/continue", chatId: -1001, userId: 42, updateId: 2);

        // Act
        var denied = await host.DispatchAsync(update, ct);
        var deniedInvocations = invocations;

        var key = new ConversationStateKey(
            new BotId(100),
            new UserId(42),
            new ChatId(-1001),
            ConversationStateName.Onboarding);

        await repository.UpsertAsync(
            key,
            new FlowState(1, FlowStatus.Started),
            ct);

        var allowed = await host.DispatchAsync(update, ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, denied);
        Assert.Equal(0, deniedInvocations);
        Assert.Equal(DispatchResult.Dispatched, allowed);
        Assert.Equal(1, invocations);
    }
}
