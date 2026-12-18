using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Trivium.Hosting.RateLimiting;

namespace Trivium.RateLimiting;

/// <summary>Registers the outbound request limiter used by <c>ITelegramBotClient</c> decorators.</summary>
public static class OutboundRateLimitingServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Telegram-aware in-memory outbound limiter. The in-memory implementation is single process only:
        /// limits are not shared between instances. Call it after <c>AddTrivium</c>; repeated calls do not replace an
        /// explicitly registered backend.
        /// </summary>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the service collection is <see langword="null"/>.
        /// </exception>
        public IServiceCollection AddOutboundRateLimiting()
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddOptions<OutboundRateLimitOptions>();
            services.TryAddSingleton<IOutboundRateLimiter>(provider =>
            {
                var optionsAccessor = provider.GetRequiredService<IOptions<OutboundRateLimitOptions>>();
                var options = optionsAccessor.Value;
                var timeProvider = provider.GetService<TimeProvider>() ?? TimeProvider.System;

                return new InMemoryOutboundRateLimiter(options, timeProvider);
            });

            return services;
        }

        /// <summary>
        /// Registers a shared outbound limiter of type <typeparamref name="T"/>, replacing a previously registered
        /// limiter. The backend must be safe for concurrent calls and is resolved as a singleton. Call it after
        /// <c>AddTrivium</c>.
        /// </summary>
        /// <typeparam name="T">The application's shared outbound limiter implementation.</typeparam>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the service collection is <see langword="null"/>.
        /// </exception>
        public IServiceCollection AddOutboundRateLimiting<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>()
            where T : class, IOutboundRateLimiter
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddOptions<OutboundRateLimitOptions>();
            services.RemoveAll<IOutboundRateLimiter>();
            services.AddSingleton<IOutboundRateLimiter, T>();

            return services;
        }
    }
}
