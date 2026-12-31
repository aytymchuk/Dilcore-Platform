using Dilcore.Data.Contracts;
using Dilcore.Data.Core;
using Dilcore.Data.Store;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Data.WebApi;

/// <summary>
/// Service collection extensions for Data.WebApi dependency injection.
/// </summary>
public static class WebApplicationBuilderExtensions
{
    /// <summary>
    /// Adds all Data module services including Core and Store components.
    /// </summary>
    public static WebApplicationBuilder AddDataModule(this WebApplicationBuilder builder)
    {
        builder.Services.AddDataApplication();
        builder.Services.ConfigureHttpJsonOptions(AddRecordJson);
        builder.Services.AddDataStore();
        builder.Services.AddValidatorsFromAssembly(typeof(WebApplicationBuilderExtensions).Assembly);

        return builder;
    }

    private static void AddRecordJson(JsonOptions options) =>
        options.SerializerOptions.Converters.Add(new JObjectJsonConverter());
}