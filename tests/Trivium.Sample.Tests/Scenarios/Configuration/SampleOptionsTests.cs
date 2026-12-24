extern alias BusinessSample;
extern alias CheckoutSample;
extern alias MultiBotSample;
extern alias PollingSample;
extern alias WebhookSample;
using BusinessSampleOptions = BusinessSample::Trivium.Sample.Business.Options.SampleOptions;
using CheckoutSampleOptions = CheckoutSample::Trivium.Sample.Checkout.Options.SampleOptions;
using MultiBotSampleOptions = MultiBotSample::Trivium.Sample.MultiBot.Options.SampleOptions;
using PollingSampleOptions = PollingSample::Trivium.Sample.Polling.Options.SampleOptions;
using PostgresSampleOptions = Trivium.Sample.Postgres.Options.SampleOptions;
using RedisSampleOptions = Trivium.Sample.Redis.Options.SampleOptions;
using SampleBotOptions = MultiBotSample::Trivium.Sample.MultiBot.Options.SampleBotOptions;
using WebhookSampleOptions = WebhookSample::Trivium.Sample.Webhook.Options.SampleOptions;

namespace Trivium.Sample.Tests.Scenarios.Configuration;

public sealed class SampleOptionsTests
{
    [Fact]
    public void BusinessSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new BusinessSampleOptions
        {
            Token = "100:token",
            WebhookSecret = "secret",
            Username = "business_bot"
        };

        // Assert
        Assert.Equal("100:token", options.Token);
        Assert.Equal("secret", options.WebhookSecret);
        Assert.Equal("business_bot", options.Username);
    }

    [Fact]
    public void MultiBotSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new MultiBotSampleOptions
        {
            SupportBot = new SampleBotOptions
            {
                Token = "100:token",
                Username = "support_bot"
            },
            ShopBot = new SampleBotOptions
            {
                Token = "200:token",
                Username = "shop_bot"
            }
        };

        // Assert
        Assert.Equal("100:token", options.SupportBot.Token);
        Assert.Equal("support_bot", options.SupportBot.Username);
        Assert.Equal("200:token", options.ShopBot.Token);
        Assert.Equal("shop_bot", options.ShopBot.Username);
    }

    [Fact]
    public void CheckoutSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new CheckoutSampleOptions
        {
            Token = "100:token",
            UseTestEnvironment = true
        };

        // Assert
        Assert.Equal("100:token", options.Token);
        Assert.True(options.UseTestEnvironment);
    }

    [Fact]
    public void PollingSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new PollingSampleOptions
        {
            Token = "100:token",
            Username = "polling_bot",
            OwnerUserId = 7
        };

        // Assert
        Assert.Equal("100:token", options.Token);
        Assert.Equal("polling_bot", options.Username);
        Assert.Equal(7, options.OwnerUserId);
    }

    [Fact]
    public void PostgresSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new PostgresSampleOptions
        {
            Token = "100:token",
            WebhookSecret = "secret",
            Username = "postgres_bot"
        };

        // Assert
        Assert.Equal("100:token", options.Token);
        Assert.Equal("secret", options.WebhookSecret);
        Assert.Equal("postgres_bot", options.Username);
    }

    [Fact]
    public void RedisSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new RedisSampleOptions
        {
            Token = "100:token",
            WebhookSecret = "secret",
            Username = "redis_bot"
        };

        // Assert
        Assert.Equal("100:token", options.Token);
        Assert.Equal("secret", options.WebhookSecret);
        Assert.Equal("redis_bot", options.Username);
    }

    [Fact]
    public void WebhookSampleOptions_ExposeTheConfiguredValues()
    {
        // Act
        var options = new WebhookSampleOptions
        {
            Token = "100:token",
            WebhookSecret = "secret",
            Username = "webhook_bot",
            WebhookUrl = "https://example.test/trivium/bots/100/updates"
        };

        // Assert
        Assert.Equal("100:token", options.Token);
        Assert.Equal("secret", options.WebhookSecret);
        Assert.Equal("webhook_bot", options.Username);
        Assert.Equal("https://example.test/trivium/bots/100/updates", options.WebhookUrl);
    }
}
