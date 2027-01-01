using Ardalis.Result;
using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Infrastructure.Providers;

namespace RiverBooks.Payments.Tests.Infrastructure;

public class StubPaymentProviderTests
{
  private static readonly CreatePaymentDetails _details = new(
    Guid.NewGuid(),
    Guid.NewGuid(),
    46.75m,
    Currency.EGP,
    PaymentMethod.Card);

  [Fact]
  public async Task ConfirmPaymentAsyncDefaultsToConfirmingAsync()
  {
    var provider = new StubPaymentProvider();

    var result = await provider.ConfirmPaymentAsync(_details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Confirmed);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncCanBeConfiguredToDeclineAsync()
  {
    var provider = new StubPaymentProvider();
    provider.ConfirmBehavior = _ => Task.FromResult(
      Result.Success<PaymentConfirmation>(PaymentConfirmation.Declined));

    var result = await provider.ConfirmPaymentAsync(_details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Declined);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncCanBeConfiguredToReportPendingAsync()
  {
    var provider = new StubPaymentProvider();
    provider.ConfirmBehavior = _ => Task.FromResult(
      Result.Success<PaymentConfirmation>(PaymentConfirmation.Pending));

    var result = await provider.ConfirmPaymentAsync(_details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Pending);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncCanBeConfiguredToReturnAnErrorAsync()
  {
    var provider = new StubPaymentProvider();
    provider.ConfirmBehavior = _ => Task.FromResult(
      Result<PaymentConfirmation>.Error("boom"));

    var result = await provider.ConfirmPaymentAsync(_details);

    result.IsSuccess.Should().BeFalse();
  }

  [Fact]
  public async Task CreatePaymentAsyncStillSucceedsAsync()
  {
    var provider = new StubPaymentProvider();

    var result = await provider.CreatePaymentAsync(_details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(_details.PaymentId);
  }
}
