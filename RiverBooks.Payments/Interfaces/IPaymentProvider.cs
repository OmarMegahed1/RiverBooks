using Ardalis.Result;

namespace RiverBooks.Payments.Interfaces;

/// <summary>
/// Abstraction over the external payment provider (Paymob in production, a stub in tests).
/// </summary>
public interface IPaymentProvider
{
  Task<Result<Guid>> CreatePaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default);
}
