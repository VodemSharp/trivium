using Trivium.Testing.Builders;

namespace Trivium.Docs.Snippets.Cookbook;

internal static class TestingExamples
{
    internal static void CreateSampleUpdates()
    {
        #region builders
        var message = UpdateBuilder.CreateMessage("/echo hello", chatId: 42, userId: 7);
        var callback = UpdateBuilder.CreateCallbackQuery("page:2");
        var preCheckout = UpdateBuilder.CreatePreCheckoutQuery(userId: 42);
        #endregion builders

        _ = message;
        _ = callback;
        _ = preCheckout;
    }
}
