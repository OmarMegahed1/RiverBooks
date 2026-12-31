using Ardalis.Result;
using FluentAssertions;
using RiverBooks.Payments.Infrastructure.Providers;

namespace RiverBooks.Payments.Tests.Infrastructure;

public class StubPaymentProviderTests
{
  [Fact]
  public async Task ConfirmPaymentAsyncDefaultsToConfirmingAsync()
  {
    var provider = new StubPaymentProvider();

    var result = await provider.ConfirmPaymentAsync(Guid.NewGuid());

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().BeTrue();
  }

  [Fact]
  public async Task ConfirmPaymentAsyncCanBeConfiguredToDeclineAsync()
  {
    var provider = new StubPaymentProvider();
    provider.ConfirmBehavior = _ => Task.FromResult(Result.Success<bool>(false));

    var result = await provider.ConfirmPaymentAsync(Guid.NewGuid());

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().BeFalse();
  }

  [Fact]
  public async Task ConfirmPaymentAsyncCanBeConfiguredToReturnAnErrorAsync()
  {
    var provider = new StubPaymentProvider();
    provider.ConfirmBehavior = _ => Task.FromResult(Result<bool>.Error("boom"));

    var result = await provider.ConfirmPaymentAsync(Guid.NewGuid());

    result.IsSuccess.Should().BeFalse();
  }

  [Fact]
  public async Task CreatePaymentAsyncStillSucceedsAsync()
  {
    var provider = new StubPaymentProvider();
    var paymentId = Guid.NewGuid();

    var result = await provider.CreatePaymentAsync(paymentId);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(paymentId);
  }
}
