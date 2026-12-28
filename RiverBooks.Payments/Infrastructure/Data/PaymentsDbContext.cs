using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RiverBooks.Payments.Domain;

namespace RiverBooks.Payments.Infrastructure.Data;

internal class PaymentsDbContext : DbContext
{
  public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options)
    : base(options)
  {
  }

  public DbSet<Payment> Payments { get; set; }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.HasDefaultSchema("Payments");

    modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
  }

  protected override void ConfigureConventions(
    ModelConfigurationBuilder configurationBuilder)
  {
    configurationBuilder.Properties<decimal>()
      .HavePrecision(18, 6);
  }
}
