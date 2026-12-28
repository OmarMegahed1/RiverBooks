using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RiverBooks.Payments.Domain;

namespace RiverBooks.Payments.Infrastructure.Data;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
  void IEntityTypeConfiguration<Payment>.Configure(EntityTypeBuilder<Payment> builder)
  {
    builder
      .Property(x => x.Id)
      .ValueGeneratedNever();

    builder
      .Property(x => x.Amount)
      .IsRequired();

    builder
      .Property(x => x.Currency)
      .HasConversion<string>()
      .HasMaxLength(3)
      .IsRequired();

    builder
      .Property(x => x.Method)
      .HasConversion<string>()
      .HasMaxLength(20)
      .IsRequired();

    builder
      .Property(x => x.Status)
      .HasConversion<string>()
      .HasMaxLength(20)
      .IsRequired();

    // Exactly one Payment per Order in v1; a concurrent race for the last seat
    // is rejected by the database and surfaced as Conflict by the use case.
    builder.HasIndex(x => x.OrderId)
      .IsUnique()
      .HasDatabaseName("IX_Payments_OrderId");
  }
}
