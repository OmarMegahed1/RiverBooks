using Ardalis.Result;

namespace RiverBooks.Payments.Interfaces;

/// <summary>
/// Abstraction over the external payment provider (Paymob in production, a stub in tests).
/// </summary>
public interface IPaymentProvider
{
  Task<Result<Guid>> CreatePaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default);

  /// <summary>
  /// Asks the provider to confirm a Payment. The outcome is supplied by the
  /// provider only: <see langword="true"/> means the provider confirmed the
  /// Payment, <see langword="false"/> means the provider declined it, and
  /// an error result means no reliable answer was received.
  /// </summary>
  Task<Result<bool>> ConfirmPaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default);
}
