using Ardalis.Result;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.Interfaces;

/// <summary>
/// Abstraction over the external payment provider (Paymob in production, a stub in tests).
/// </summary>
public interface IPaymentProvider
{
  Task<Result<Guid>> CreatePaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default);

  /// <summary>
  /// Asks the provider to confirm a Payment for the given details. The outcome is
  /// supplied by the provider only: <see cref="PaymentConfirmation.Confirmed"/>
  /// means the provider confirmed the Payment, <see cref="PaymentConfirmation.Declined"/>
  /// means the provider declined it, and <see cref="PaymentConfirmation.Pending"/>
  /// or an error result means no reliable answer was received.
  /// </summary>
  Task<Result<PaymentConfirmation>> ConfirmPaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default);
}
