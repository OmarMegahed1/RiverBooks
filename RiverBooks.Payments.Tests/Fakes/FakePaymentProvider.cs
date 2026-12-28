using Ardalis.Result;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Tests.Fakes;

internal sealed class FakePaymentProvider : IPaymentProvider
{
  public bool Fail { get; set; }
  public int CallCount { get; private set; }

  public Task<Result<Guid>> CreatePaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default)
  {
    CallCount++;
    return Fail
      ? Task.FromResult(Result<Guid>.Error("Provider rejected the payment."))
      : Task.FromResult(Result.Success<Guid>(paymentId));
  }
}
