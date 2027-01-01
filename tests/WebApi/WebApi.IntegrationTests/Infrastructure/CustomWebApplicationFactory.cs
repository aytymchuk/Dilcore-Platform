using Dilcore.MultiTenant.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Refit;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public FakeUser FakeUser { get; } = new FakeUser();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // No host configuration override needed here as we use ConfigureAppConfiguration
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration(ConfigureTestConfiguration);
        builder.ConfigureServices(ConfigureTestServices);
    }

    /// <summary>
    /// Configure the fake user for testing. This can be called before or during test execution.
    /// </summary>
    public CustomWebApplicationFactory ConfigureFakeUser(Action<FakeUser> configure)
    {
        configure(FakeUser);
        return this;
    }

    /// <summary>
    /// Creates a disposable typed Refit client, optionally scoped to a tenant.
    /// </summary>
    public IDisposableClient<TClient> CreateTypedClient<TClient>(string? tenantId = null) where TClient : class
    {
        var httpClient = CreateTenantHttpClient(tenantId);
        var typedClient = RestService.For<TClient>(httpClient, SettingsFor<TClient>());
        return new DisposableClient<TClient>(typedClient, httpClient);
    }

    // Records travel as JObject, so their client has settings of its own.
    private static RefitSettings? SettingsFor<TClient>() =>
        typeof(TClient) == typeof(Dilcore.WebApi.Client.Clients.IDataClient)
            ? Dilcore.WebApi.Client.ServiceCollectionExtensions.CreateDataRefitSettings()
            : null;

    public HttpClient CreateTenantHttpClient(string? tenantId)
    {
        var httpClient = CreateClient();
        AddTenantHeader(httpClient, tenantId);
        return httpClient;
    }

    /// <summary>
    /// Creates a disposable IIdentityClient, optionally scoped to a tenant.
    /// </summary>
    public IDisposableClient<IIdentityClient> CreateIdentityClient(string? tenantId = null)
    {
        return CreateTypedClient<IIdentityClient>(tenantId);
    }

    /// <summary>
    /// Creates a disposable ITenancyClient, optionally scoped to a tenant.
    /// </summary>
    public IDisposableClient<ITenancyClient> CreateTenancyClient(string? tenantId = null)
    {
        return CreateTypedClient<ITenancyClient>(tenantId);
    }

    private static void ConfigureTestConfiguration(WebHostBuilderContext context, IConfigurationBuilder config)
    {
        config.AddInMemoryCollection(CreateTestConfiguration());
    }

    private static Dictionary<string, string?> CreateTestConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["GrainsSettings:ClusterId"] = "test-cluster",
            ["GrainsSettings:ServiceId"] = "test-service",
            ["GrainsSettings:StorageAccountName"] = "", // Force empty to disable Azure Clustering
            ["AppConfigEndpoint"] = "", // Disable Azure App Configuration in tests
            ["MongoDbSettings:ConnectionString"] = TestContainerFixture.MongoDbConnectionString
        };
    }

    private void ConfigureTestServices(IServiceCollection services)
    {
        services.AddSingleton(FakeUser);
        RemoveOpenTelemetryServices(services);
        ConfigureAuthentication(services);
    }

    protected virtual void ConfigureAuthentication(IServiceCollection services)
    {
        RemoveAuthenticationServices(services);
        services.AddScoped<IClaimsTransformation, Dilcore.WebApi.Authentication.UserClaimsTransformation>();
        AddTestAuthentication(services);
    }

    private static void AddTestAuthentication(IServiceCollection services)
    {
        services.AddAuthentication(ConfigureTestAuthentication)
        .AddScheme<AuthenticationSchemeOptions, MockAuthenticationHandler>("Test", _ => { });
    }

    private static void ConfigureTestAuthentication(AuthenticationOptions options)
    {
        options.DefaultAuthenticateScheme = "Test";
        options.DefaultChallengeScheme = "Test";
    }

    private static void AddTenantHeader(HttpClient httpClient, string? tenantId)
    {
        if (string.IsNullOrEmpty(tenantId))
        {
            return;
        }

        httpClient.DefaultRequestHeaders.Add(TenantConstants.HeaderName, tenantId);
    }

    private static void RemoveOpenTelemetryServices(IServiceCollection services)
    {
        var otelServices = services.Where(IsOpenTelemetryService).ToList();
        RemoveDescriptors(services, otelServices);
    }

    private static bool IsOpenTelemetryService(ServiceDescriptor descriptor)
    {
        return HasOpenTelemetryNamespace(descriptor.ServiceType.Namespace)
            || HasOpenTelemetryNamespace(descriptor.ImplementationType?.Namespace)
            || HasOpenTelemetryGenericArgument(descriptor.ServiceType)
            || HasOpenTelemetryNamespace(descriptor.ImplementationFactory?.Method.DeclaringType?.Namespace)
            || DependsOnOpenTelemetry(descriptor.ImplementationFactory)
            || HasOpenTelemetryAssembly(descriptor.ImplementationFactory?.Method.Module.Assembly.FullName);
    }

    private static bool HasOpenTelemetryNamespace(string? ns)
    {
        return ns?.StartsWith("OpenTelemetry", StringComparison.Ordinal) == true;
    }

    private static bool HasOpenTelemetryGenericArgument(Type serviceType)
    {
        return serviceType.IsGenericType
            && serviceType.GetGenericArguments().Any(t => HasOpenTelemetryNamespace(t.Namespace));
    }

    // OptionsBuilder.Configure<TDependency> names its dependency only in the factory's closure type.
    private static bool DependsOnOpenTelemetry(Delegate? factory)
    {
        return factory?.Method.DeclaringType is { } closure && HasOpenTelemetryGenericArgument(closure);
    }

    private static bool HasOpenTelemetryAssembly(string? assemblyName)
    {
        return assemblyName?.Contains("OpenTelemetry", StringComparison.Ordinal) == true;
    }

    private static void RemoveAuthenticationServices(IServiceCollection services)
    {
        var authServices = services.Where(IsRemovableAuthenticationService).ToList();
        RemoveDescriptors(services, authServices);
    }

    private static bool IsRemovableAuthenticationService(ServiceDescriptor descriptor)
    {
        return IsAuthenticationServiceType(descriptor.ServiceType) && !IsDilcoreAuthentication(descriptor);
    }

    private static bool IsAuthenticationServiceType(Type serviceType)
    {
        var fullName = serviceType.FullName;
        return ContainsIgnoreCase(fullName, "Authentication")
            || ContainsIgnoreCase(fullName, "JwtBearer");
    }

    private static bool IsDilcoreAuthentication(ServiceDescriptor descriptor)
    {
        return ContainsDilcoreAuthentication(descriptor.ServiceType.Namespace)
            || ContainsDilcoreAuthentication(descriptor.ImplementationType?.Namespace);
    }

    private static bool ContainsDilcoreAuthentication(string? ns)
    {
        return ns?.Contains("Dilcore.Authentication") == true;
    }

    private static bool ContainsIgnoreCase(string? value, string fragment)
    {
        return value?.Contains(fragment, StringComparison.OrdinalIgnoreCase) == true;
    }

    private static void RemoveDescriptors(IServiceCollection services, List<ServiceDescriptor> descriptors)
    {
        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }
    }
}