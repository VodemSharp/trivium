using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Trivium.Dispatch;

namespace Trivium.Deduplication;

/// <summary>Registers the deduplication ingress filter and a deduplicator implementation.</summary>
public static class DeduplicationServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the deduplication filter and the bounded in-memory deduplicator. The in-memory implementation is
        /// single process only: entries reset on restart and are not shared between instances. Call it after
        /// <c>AddTrivium</c>; repeated calls do not duplicate the filter or the deduplicator.
        /// </summary>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the service collection is <see langword="null"/>.
        /// </exception>
        public IServiceCollection AddDeduplication()
        {
            ArgumentNullException.ThrowIfNull(services);

            AddDeduplicationServices(services);

            services.TryAddSingleton<IUpdateDeduplicator>(provider =>
            {
                var optionsAccessor = provider.GetRequiredService<IOptions<DeduplicationOptions>>();
                var options = optionsAccessor.Value;
                var timeProvider = provider.GetService<TimeProvider>() ?? TimeProvider.System;

                return new InMemoryUpdateDeduplicator(options, timeProvider);
            });

            return services;
        }

        // ReSharper disable once UnusedMethodReturnValue.Global
        /// <summary>
        /// Registers the deduplication filter and a shared backend of type <typeparamref name="T"/>, replacing a
        /// previously registered deduplicator. The backend must be safe for concurrent calls and is resolved as a
        /// singleton. Call it after <c>AddTrivium</c>.
        /// </summary>
        /// <typeparam name="T">The application's shared deduplicator implementation.</typeparam>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the service collection is <see langword="null"/>.
        /// </exception>
        public IServiceCollection AddDeduplication<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>()
            where T : class, IUpdateDeduplicator
        {
            ArgumentNullException.ThrowIfNull(services);

            AddDeduplicationServices(services);

            services.RemoveAll<IUpdateDeduplicator>();
            services.AddSingleton<IUpdateDeduplicator, T>();

            return services;
        }
    }

    private static void AddDeduplicationServices(IServiceCollection services)
    {
        services.AddOptions<DeduplicationOptions>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IUpdateIngressFilter, UpdateDeduplicationFilter>());
        services.TryAddSingleton<IUpdateIngress>(provider =>
            new UpdateIngress([.. provider.GetServices<IUpdateIngressFilter>()]));
    }
}
