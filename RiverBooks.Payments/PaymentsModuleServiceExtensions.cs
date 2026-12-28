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

    // v1: the stub provider backs payment initiation; the Paymob HTTP-client
    // implementation replaces it when provider integration is added.
    services.AddScoped<IPaymentProvider, StubPaymentProvider>();

    // if using MediatR in this module, add any assemblies that contain handlers to the list
    mediatRAssemblies.Add(typeof(PaymentsModuleServiceExtensions).Assembly);

    logger.Information("{Module} module services registered", "Payments");

    return services;
  }
}
