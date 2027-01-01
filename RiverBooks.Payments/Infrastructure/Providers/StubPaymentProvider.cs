using Ardalis.Result;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Infrastructure.Providers;

/// <summary>
/// Provider stub that simulates payment initiation and confirmation.
/// The real Paymob HTTP client takes its place when provider integration
/// is added.
/// </summary>
internal class StubPaymentProvider : IPaymentProvider
{
  /// <summary>
  /// When set, determines the outcome of <see cref="ConfirmPaymentAsync"/>.
  /// When null, confirmations succeed.
  /// </summary>
  public Func<CreatePaymentDetails, Task<Result<PaymentConfirmation>>>? ConfirmBehavior { get; set; }

  public Task<Result<Guid>> CreatePaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    // Simulate the provider accepting the payment.
    return Task.FromResult(Result.Success(details.PaymentId));
  }

  public Task<Result<PaymentConfirmation>> ConfirmPaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    return ConfirmBehavior is null
      ? Task.FromResult(Result.Success<PaymentConfirmation>(PaymentConfirmation.Confirmed))
      : ConfirmBehavior(details);
  }
}
