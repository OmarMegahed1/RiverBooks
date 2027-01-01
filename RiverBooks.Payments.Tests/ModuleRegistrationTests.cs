using System.Reflection;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RiverBooks.Payments;
using RiverBooks.Payments.Interfaces;
using RiverBooks.Payments.Infrastructure.Providers;

namespace RiverBooks.Payments.Tests;

public class ModuleRegistrationTests
{
  private static IServiceCollection BuildServicesWithInMemoryConfig(
    (string Key, string? Value)[] values)
  {
    var config = new ConfigurationManager();
    config.AddInMemoryCollection(values
      .Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)));
    var services = new ServiceCollection();
    return services.AddPaymentsModuleServices(
      config,
      new Serilog.LoggerConfiguration().CreateLogger(),
      new List<Assembly>());
  }

  private static void WithEnvironmentVariablesCleared(Action act)
  {
    var previousAspNetCore = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
    var previousDotnet = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
    Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", null);
    Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", null);
    try
    {
      act();
    }
    finally
    {
      Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", previousAspNetCore);
      Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", previousDotnet);
    }
  }

  private static (string Key, string? Value)[] CompletePaymobConfig(
    (string Key, string? Value)[] config)
  {
    return config
      .Concat([
        ("Paymob:BaseUrl", "https://accept.paymob.com"),
        ("Paymob:SecretKey", "secret-key"),
        ("Paymob:ApiKey", "api-key"),
        ("Paymob:IntegrationIds:Card", "123"),
        ("Paymob:IntegrationIds:VodafoneCash", "456"),
        ("Paymob:IntegrationIds:Fawry", "789")
      ])
      .ToArray();
  }

  [Fact]
  public void RegistersTheStubProviderInDevelopmentWithoutCredentials()
  {
    var services = BuildServicesWithInMemoryConfig(
      [("environment", "Development")]);

    using var provider = services.BuildServiceProvider();

    provider.GetRequiredService<IPaymentProvider>()
      .Should().BeOfType<StubPaymentProvider>();
  }

  [Fact]
  public void RegistersTheStubProviderInTestingWithoutCredentials()
  {
    var services = BuildServicesWithInMemoryConfig(
      [("environment", "Testing")]);

    using var provider = services.BuildServiceProvider();

    provider.GetRequiredService<IPaymentProvider>()
      .Should().BeOfType<StubPaymentProvider>();
  }

  [Fact]
  public void DoesNotRegisterTheStubWhenTheEnvironmentNameIsLowercase()
  {
    var act = () => BuildServicesWithInMemoryConfig(
      [("environment", "development")]);

    act.Should().Throw<InvalidOperationException>()
      .WithMessage("*required outside Development and Testing*");
  }

  [Fact]
  public void RequiresFullConfigurationWhenTheEnvironmentIsUnset()
  {
    WithEnvironmentVariablesCleared(() =>
    {
      var act = () =>
      {
        var services = BuildServicesWithInMemoryConfig([]);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IPaymentProvider>();
      };

      act.Should().Throw<InvalidOperationException>()
        .WithMessage("*required outside Development and Testing*");
    });
  }

  [Fact]
  public void RequiresFullConfigurationInProduction()
  {
    var act = () => BuildServicesWithInMemoryConfig(
      [("environment", "Production")]);

    act.Should().Throw<InvalidOperationException>()
      .WithMessage("*Base*Url*Secret*Key*Api*Key*integration ID*");
  }

  [Fact]
  public void FailsStartupWhenCredentialsArePartiallyPresentInProduction()
  {
    var act = () => BuildServicesWithInMemoryConfig(
      [
        ("environment", "Production"),
        ("Paymob:BaseUrl", "https://accept.paymob.com"),
        ("Paymob:SecretKey", "secret-key"),
        ("Paymob:ApiKey", "api-key")
      ]);

    act.Should().Throw<InvalidOperationException>()
      .WithMessage("*IntegrationIds:Card*");
  }

  [Fact]
  public void FailsStartupWhenPartiallyConfiguredInDevelopment()
  {
    var act = () => BuildServicesWithInMemoryConfig(
      [
        ("environment", "Development"),
        ("Paymob:ApiKey", "api-key")
      ]);

    act.Should().Throw<InvalidOperationException>()
      .WithMessage("*partially configured*");
  }

  [Fact]
  public void RegistersThePaymobHttpPaymentProviderWhenFullyConfiguredInProduction()
  {
    var services = BuildServicesWithInMemoryConfig(
      CompletePaymobConfig([("environment", "Production")]));

    using var provider = services.BuildServiceProvider();

    provider.GetRequiredService<IPaymentProvider>()
      .Should().BeOfType<PaymobHttpPaymentProvider>();
  }

  [Fact]
  public void RegistersThePaymobHttpPaymentProviderWhenFullyConfiguredInDevelopment()
  {
    var services = BuildServicesWithInMemoryConfig(
      CompletePaymobConfig([("environment", "Development")]));

    using var provider = services.BuildServiceProvider();

    provider.GetRequiredService<IPaymentProvider>()
      .Should().BeOfType<PaymobHttpPaymentProvider>();
  }
}
