using Ardalis.Result;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Tests.Fakes;

internal sealed class FakePaymentProvider : IPaymentProvider
{
  public bool Fail { get; set; }

  /// <summary>Outcome of ConfirmPaymentAsync: true confirms, false declines.</summary>
  public bool ConfirmResult { get; set; } = true;

  /// <summary>When true, ConfirmPaymentAsync returns an error result.</summary>
  public bool ConfirmError { get; set; }

  public int CallCount { get; private set; }
  public int ConfirmCallCount { get; private set; }

  public Task<Result<Guid>> CreatePaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default)
  {
    CallCount++;
    return Fail
      ? Task.FromResult(Result<Guid>.Error("Provider rejected the payment."))
      : Task.FromResult(Result.Success<Guid>(paymentId));
  }

  public Task<Result<bool>> ConfirmPaymentAsync(Guid paymentId,
    CancellationToken cancellationToken = default)
  {
    ConfirmCallCount++;
    if (ConfirmError)
    {
      return Task.FromResult(Result<bool>.Error("Provider could not confirm the payment."));
    }

    return Task.FromResult(Result.Success<bool>(ConfirmResult));
  }
}
