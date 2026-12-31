using Trivium.Hosting.Configuration;

namespace Trivium.Docs.Snippets.Cookbook;

internal static class MultiBotExamples
{
    internal static void ConfigureBots(TriviumBuilder trivium, string supportToken, string shopToken)
    {
        #region registration
        trivium.AddBot("support", bot => bot
            .UsePolling()
            .WithToken(supportToken)
            .WithUsername("docs_support_bot")
            .WithCommandSync(CommandSyncMode.MissingOnly));

        trivium.AddBot("shop", bot => bot
            .UseWebhook(options => options.Secret = "shop-webhook-secret")
            .WithToken(shopToken)
            .WithUsername("docs_shop_bot"));
        #endregion registration
    }
}
