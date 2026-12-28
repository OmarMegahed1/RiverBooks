using Ardalis.Result;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Infrastructure.Providers;

/// <summary>
/// Provider stub that simulates payment initiation. The real Paymob HTTP
/// client takes its place when provider integration is added.
/// </summary>
internal class StubPaymentProvider : IPaymentProvider
{
  public Task<Result<Guid>> CreatePaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default)
  {
    // Simulate the provider accepting the payment.
    return Task.FromResult(Result.Success(paymentId));
  }
}
