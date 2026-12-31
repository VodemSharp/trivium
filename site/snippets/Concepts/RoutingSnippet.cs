using Trivium.Dispatch;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Concepts;

[BotController]
[Bot("docs-routing-templates")]
internal static class RoutingTemplateController
{
    #region templates
    [MessageCommand("/move {direction} {steps}")]
    [CallbackQuery("v1:menu:{section}:{action}")]
    [WidgetQuery("date:select:{date}")]
    [InlineQuery("search {term}")]
    #endregion templates
    [CommandDescription("Move in a direction.")]
    public static Task HandleTemplateAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Matched.", ct);
    }
}

[Bot("docs-routing-admin")]
#region admin-controller
[BotController]
[OwnerOnly]
internal static class AdminController
{
    [MessageCommand("/admin")]
    [CommandDescription("Open the admin panel.")]
    public static Task OpenPanelAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Admin panel", ct);
    }
}
#endregion admin-controller

#region middleware
internal sealed class AuditMiddleware : IUpdateMiddleware
{
    public ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
    {
        ctx.Items["audited"] = true;

        return pipeline(ctx);
    }
}
#endregion middleware

[Bot("docs-concepts")]
#region concept-start
[BotController]
internal static class StartController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium bot is running.", ct);
    }
}
#endregion concept-start
