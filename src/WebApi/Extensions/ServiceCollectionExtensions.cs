using Dilcore.Authentication.Http.Extensions;
using Dilcore.Blueprints.Store;
using Dilcore.Data.Store;
using Dilcore.Data.WebApi;
using Dilcore.Identity.Store;
using Dilcore.MongoDB.DependencyInjection;
using Dilcore.MongoDB.Extensions;
using Dilcore.MongoDB.NewtonsoftJson;
using Finbuckle.MultiTenant;
using Dilcore.Tenancy.Store;
using Microsoft.AspNetCore.Authentication;
using Dilcore.Configuration.Extensions;
using Dilcore.CorrelationId.Extensions.OpenApi;
using Dilcore.CorrelationId.Http.Extensions;
using Dilcore.Extensions.OpenApi;
using Dilcore.Extensions.OpenApi.Abstractions;
using Dilcore.FluentValidation.Extensions.MinimalApi;
using Dilcore.FluentValidation.Extensions.OpenApi;
using Dilcore.Identity.WebApi;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Extensions.OpenApi;
using Dilcore.MultiTenant.Http.Extensions;
using Dilcore.Telemetry.Extensions.OpenTelemetry;
using Dilcore.Blueprints.WebApi;
using Dilcore.Tenancy.WebApi;
using Dilcore.WebApi.Infrastructure;
using Dilcore.WebApi.Infrastructure.Exceptions;
using Dilcore.WebApi.Middleware;
using Dilcore.WebApi.Settings;
using Microsoft.AspNetCore.OpenApi;

namespace Dilcore.WebApi.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAppSettings(configuration);
        services.AddOpenApiServices(configuration);
        services.AddCorrelationIdTracking();
        services.AddProblemDetailsServices();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddCorsPolicy();
        services.AddFluentValidation(typeof(Program).Assembly);
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        services.AddTelemetry(configuration, environment);
        return services;
    }

    public static IServiceCollection AddAuthenticationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformAuthentication(configuration);
        services.AddScoped<IClaimsTransformation, Authentication.UserClaimsTransformation>();
        services.AddScoped<UserTenantAuthorizeMiddleware>();
        return services;
    }

    public static IServiceCollection AddMultiTenancyServices(this IServiceCollection services)
    {
        services.AddMultiTenancy<AppTenantInfo>(ConfigureTenantStore);

        return services;
    }

    public static WebApplicationBuilder AddDomainModules(this WebApplicationBuilder builder)
    {
        var connectionString = ReadMongoConnectionString(builder.Configuration);

        RegisterMongo(builder, connectionString);
        builder.AddIdentityModule();
        builder.AddTenancyModule();
        builder.AddBlueprintsModule();
        builder.AddDataModule();
        return builder;
    }

    private static string ReadMongoConnectionString(IConfiguration configuration)
    {
        var settings = configuration.GetRequiredSettings<MongoDbSettings>();
        if (string.IsNullOrWhiteSpace(settings.ConnectionString))
        {
            throw new InvalidOperationException("MongoDbSettings:ConnectionString is not configured.");
        }

        return settings.ConnectionString;
    }

    private static void RegisterMongo(WebApplicationBuilder builder, string connectionString)
    {
        const string clusterName = "primary";
        builder.Services.AddMongoDb(ConfigureMongo);
        builder.Services.AddNewtonsoftJsonDocuments();

        void ConfigureMongo(IMongoDbBuilder mongo)
        {
            mongo
                .AddCluster(clusterName, ConfigureCluster)
                .AddIdentityDatabase(clusterName)
                .AddTenancyDatabase(clusterName)
                .AddBlueprintsDatabase(clusterName)
                .AddDataDatabase(clusterName);
        }

        void ConfigureCluster(IMongoClusterBuilder cluster) => cluster.UseConnectionString(connectionString);
    }

    private static void AddOpenApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        var appSettings = configuration.GetRequiredSettings<ApplicationSettings>();
        var authSettings = configuration.GetRequiredSettings<AuthenticationSettings>();
        var buildVersion = configuration[Configuration.AspNetCore.Constants.BuildVersionKey]
            ?? Configuration.AspNetCore.Constants.DefaultBuildVersion;

        services.AddOpenApiDocumentation(ConfigureOpenApi);

        void ConfigureOpenApi(OpenApiSettings options) =>
            ConfigureOpenApiSettings(options, appSettings, authSettings, buildVersion);
    }

    private static void ConfigureTenantStore(MultiTenantBuilder<AppTenantInfo> builder)
    {
        builder.WithStore<OrleansTenantStore>(ServiceLifetime.Scoped);
    }

    private static void ConfigureOpenApiSettings(
        OpenApiSettings options,
        ApplicationSettings appSettings,
        AuthenticationSettings authSettings,
        string buildVersion)
    {
        options.Name = appSettings.Name;
        options.Version = buildVersion;
        options.Authentication = CreateOpenApiAuthentication(authSettings);
        options.ConfigureOptions = ConfigureOpenApiOptions;
    }

    private static OpenApiAuthenticationSettings? CreateOpenApiAuthentication(AuthenticationSettings authSettings)
    {
        if (!HasClerkDocsClient(authSettings.Clerk))
        {
            return null;
        }

        var authority = authSettings.Clerk!.Authority.TrimEnd('/');
        return new OpenApiAuthenticationSettings
        {
            AuthorizationUrl = $"{authority}{ClerkDocsConstants.AuthorizePath}",
            TokenUrl = $"{authority}{ClerkDocsConstants.TokenPath}"
        };
    }

    private static bool HasClerkDocsClient(ClerkSettings? clerk)
    {
        if (clerk is null)
        {
            return false;
        }

        var hasAuthority = !string.IsNullOrWhiteSpace(clerk.Authority);
        var hasDocsClientId = !string.IsNullOrWhiteSpace(clerk.DocsClientId);
        return hasAuthority && hasDocsClientId;
    }

    private static void ConfigureOpenApiOptions(OpenApiOptions apiOptions)
    {
        apiOptions.AddMultiTenantSupport();
        apiOptions.AddCorrelationIdSupport();
        apiOptions.AddSchemaTransformer<OpenApiValidationSchemaTransformer>();
    }
}