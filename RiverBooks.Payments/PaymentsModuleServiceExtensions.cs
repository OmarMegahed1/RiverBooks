using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Serilog;
using RiverBooks.Payments.Infrastructure.Data;
using RiverBooks.Payments.Infrastructure.Providers;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments;

public static class PaymentsModuleServiceExtensions
{
  private const string PaymobHttpClientName = "PaymobHttp";

  /// <summary>
  /// Environments in which the stub provider may silently substitute for a
  /// missing Paymob configuration. In every other environment (including an
  /// unset one) a fully-configured Paymob provider is required.
  /// </summary>
  private static readonly string[] _stubAllowedEnvironments =
    ["Development", "Testing"];

  public static IServiceCollection AddPaymentsModuleServices(
    this IServiceCollection services,
    ConfigurationManager config,
    ILogger logger,
    List<System.Reflection.Assembly> mediatRAssemblies)
  {
    string? connectionString = config.GetConnectionString("PaymentsConnectionString");
    services.AddDbContext<PaymentsDbContext>(config =>
      config.UseSqlServer(connectionString));

    // Add Services
    services.AddScoped<IPaymentRepository, EfPaymentRepository>();

    var paymobSettings = config.GetSection(PaymobSettings.SectionName)
      .Get<PaymobSettings>() ?? new PaymobSettings();
    var environment = EnvironmentName(config);
    RegisterPaymentProvider(services, logger, paymobSettings, environment);

    // if using MediatR in this module, add any assemblies that contain handlers to the list
    mediatRAssemblies.Add(typeof(PaymentsModuleServiceExtensions).Assembly);

    logger.Information("{Module} module services registered", "Payments");

    return services;
  }

  private static void RegisterPaymentProvider(
    IServiceCollection services,
    ILogger logger,
    PaymobSettings settings,
    string environment)
  {
    bool stubAllowed = _stubAllowedEnvironments.Contains(environment);
    bool anyCredentialPresent = !string.IsNullOrWhiteSpace(settings.SecretKey)
      || !string.IsNullOrWhiteSpace(settings.ApiKey)
      || settings.IntegrationIds.HasAnyIntegrationId();

    // A partial configuration is invalid in every environment: either the
    // stub is running (development/test without any credentials) or Paymob
    // must be fully configured.
    if (anyCredentialPresent && !IsFullyConfigured(settings, out var missingSetting))
    {
      throw new InvalidOperationException(
        $"Paymob is only partially configured: '{missingSetting}' is required. " +
        "Provide a complete Paymob configuration or remove the configured values.");
    }

    if (!anyCredentialPresent)
    {
      if (stubAllowed)
      {
        // Development/test without credentials: the stub provider stands in
        // for Paymob so the module runs without provider configuration.
        logger.Information(
          "No Paymob configuration present; registering the stub payment provider (environment: {Environment}).",
          environment);
        services.AddScoped<IPaymentProvider, StubPaymentProvider>();
        return;
      }

      throw new InvalidOperationException(
        "Paymob is not configured; it is required outside Development and Testing environments. " +
        "Configure the Paymob section with BaseUrl, SecretKey, ApiKey and the Card, " +
        "VodafoneCash and Fawry integration IDs.");
    }

    logger.Information("Registering the Paymob HTTP payment provider (environment: {Environment}).", environment);
    services.AddHttpClient(PaymobHttpClientName);
    services.AddScoped<IPaymentProvider>(serviceProvider => new PaymobHttpPaymentProvider(
      settings,
      serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(PaymobHttpClientName)));
  }

  private static bool IsFullyConfigured(PaymobSettings settings, out string missingSetting)
  {
    missingSetting = string.Empty;
    if (string.IsNullOrWhiteSpace(settings.BaseUrl))
    {
      missingSetting = "BaseUrl";
      return false;
    }
    if (string.IsNullOrWhiteSpace(settings.SecretKey))
    {
      missingSetting = "SecretKey";
      return false;
    }
    if (string.IsNullOrWhiteSpace(settings.ApiKey))
    {
      missingSetting = "ApiKey";
      return false;
    }
    foreach (var (name, id) in new[]
    {
      ("IntegrationIds:Card", settings.IntegrationIds.Card),
      ("IntegrationIds:VodafoneCash", settings.IntegrationIds.VodafoneCash),
      ("IntegrationIds:Fawry", settings.IntegrationIds.Fawry)
    })
    {
      if (id <= 0)
      {
        missingSetting = name;
        return false;
      }
    }
    return true;
  }

  /// <summary>
  /// The environment the host is running in, falling back to the
  /// ASP.NET Core environment variables and finally to "Production"
  /// (the ASP.NET Core default when the environment is not set).
  /// </summary>
  private static string EnvironmentName(ConfigurationManager config)
  {
    return config["environment"]
      ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
      ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
      ?? "Production";
  }
}
