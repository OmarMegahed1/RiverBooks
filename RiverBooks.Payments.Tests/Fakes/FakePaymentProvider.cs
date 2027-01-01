using Ardalis.Result;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Tests.Fakes;

internal sealed class FakePaymentProvider : IPaymentProvider
{
  public bool Fail { get; set; }

  /// <summary>Outcome of ConfirmPaymentAsync: Confirmed, Declined or Pending.</summary>
  public PaymentConfirmation ConfirmOutcome { get; set; } = PaymentConfirmation.Confirmed;

  /// <summary>When true, ConfirmPaymentAsync returns an error result.</summary>
  public bool ConfirmError { get; set; }

  public int CallCount { get; private set; }
  public int ConfirmCallCount { get; private set; }

  public Task<Result<Guid>> CreatePaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    CallCount++;
    return Fail
      ? Task.FromResult(Result<Guid>.Error("Provider rejected the payment."))
      : Task.FromResult(Result.Success<Guid>(details.PaymentId));
  }

  public Task<Result<PaymentConfirmation>> ConfirmPaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    ConfirmCallCount++;
    if (ConfirmError)
    {
      return Task.FromResult(Result<PaymentConfirmation>.Error("Provider could not confirm the payment."));
    }

    return Task.FromResult(Result.Success<PaymentConfirmation>(ConfirmOutcome));
  }
}
