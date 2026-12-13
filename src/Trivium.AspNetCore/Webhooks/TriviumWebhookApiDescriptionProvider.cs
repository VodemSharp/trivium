using System.Reflection;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;

namespace Trivium.AspNetCore.Webhooks;

/// <summary>
/// Adds the webhook endpoint to API Explorer. The endpoint is mapped with a <c>RequestDelegate</c>, so it has no
/// <see cref="MethodInfo"/> metadata and the framework's endpoint provider would otherwise skip it.
/// </summary>
internal sealed class TriviumWebhookApiDescriptionProvider(EndpointDataSource endpointDataSource)
    : IApiDescriptionProvider
{
    private static readonly EmptyModelMetadataProvider _modelMetadataProvider = new();

    /// <inheritdoc />
    public int Order => -1200;

    /// <inheritdoc />
    public void OnProvidersExecuting(ApiDescriptionProviderContext context)
    {
        foreach (var endpoint in endpointDataSource.Endpoints)
        {
            if (endpoint is not RouteEndpoint routeEndpoint ||
                routeEndpoint.Metadata.GetMetadata<TriviumWebhookMetadata>() is null ||
                routeEndpoint.Metadata.GetMetadata<MethodInfo>() is not null ||
                routeEndpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is not { } httpMethodMetadata)
            {
                continue;
            }

            foreach (var httpMethod in httpMethodMetadata.HttpMethods)
            {
                context.Results.Add(CreateApiDescription(routeEndpoint, httpMethod));
            }
        }
    }

    /// <inheritdoc />
    public void OnProvidersExecuted(ApiDescriptionProviderContext context)
    {
    }

    private static ApiDescription CreateApiDescription(RouteEndpoint routeEndpoint, string httpMethod)
    {
        var apiDescription = new ApiDescription
        {
            HttpMethod = httpMethod,
            RelativePath = routeEndpoint.RoutePattern.RawText?.TrimStart('/'),
            ActionDescriptor = new ActionDescriptor
            {
                DisplayName = routeEndpoint.DisplayName,
                EndpointMetadata = routeEndpoint.Metadata.ToList()
            }
        };

        apiDescription.ParameterDescriptions.Add(new ApiParameterDescription
        {
            Name = "botId",
            Type = typeof(long),
            ModelMetadata = _modelMetadataProvider.GetMetadataForType(typeof(long)),
            Source = BindingSource.Path,
            IsRequired = true
        });

        apiDescription.ParameterDescriptions.Add(new ApiParameterDescription
        {
            Name = TriviumWebhookEndpoint.SecretHeader,
            Type = typeof(string),
            ModelMetadata = _modelMetadataProvider.GetMetadataForType(typeof(string)),
            Source = BindingSource.Header,
            IsRequired = true
        });

        AddRequestBody(apiDescription, routeEndpoint);
        AddResponseTypes(apiDescription, routeEndpoint);

        return apiDescription;
    }

    private static void AddRequestBody(ApiDescription apiDescription, RouteEndpoint routeEndpoint)
    {
        var accepts = routeEndpoint.Metadata.GetMetadata<IAcceptsMetadata>();

        if (accepts is null)
        {
            return;
        }

        // Telegram's Update graph is too large and cyclic to inline in an OpenAPI schema. Document the
        // media type, not the full Bot API payload.
        var requestType = typeof(object);

        apiDescription.ParameterDescriptions.Add(new ApiParameterDescription
        {
            Name = "update",
            Type = requestType,
            ModelMetadata = _modelMetadataProvider.GetMetadataForType(requestType),
            Source = BindingSource.Body,
            IsRequired = !accepts.IsOptional
        });

        foreach (var contentType in accepts.ContentTypes)
        {
            apiDescription.SupportedRequestFormats.Add(new ApiRequestFormat
            {
                MediaType = contentType
            });
        }
    }

    private static void AddResponseTypes(ApiDescription apiDescription, RouteEndpoint routeEndpoint)
    {
        var responseTypes = routeEndpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>();

        foreach (var responseType in responseTypes)
        {
            apiDescription.SupportedResponseTypes.Add(new ApiResponseType
            {
                StatusCode = responseType.StatusCode,
                Type = responseType.Type,
                Description = responseType.Description
            });
        }
    }
}
