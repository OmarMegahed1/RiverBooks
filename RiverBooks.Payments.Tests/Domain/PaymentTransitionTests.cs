using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;

namespace RiverBooks.Payments.Tests.Domain;

public class PaymentTransitionTests
{
  private static Payment CreatePendingPayment()
  {
    return Payment.Create(Guid.NewGuid(), Guid.NewGuid(), 46.75m, PaymentMethod.Card);
  }

  [Fact]
  public void NewlyCreatedPaymentIsPending()
  {
    var payment = CreatePendingPayment();

    payment.Status.Should().Be(PaymentStatus.Pending);
  }

  [Fact]
  public void ConfirmTransitionsPendingPaymentToPaid()
  {
    var payment = CreatePendingPayment();

    payment.Confirm();

    payment.Status.Should().Be(PaymentStatus.Paid);
  }

  [Fact]
  public void FailTransitionsPendingPaymentToFailed()
  {
    var payment = CreatePendingPayment();

    payment.Fail();

    payment.Status.Should().Be(PaymentStatus.Failed);
  }

  [Fact]
  public void ConfirmThrowsWhenPaymentIsNotPending()
  {
    var payment = CreatePendingPayment();
    payment.Confirm();

    var act = () => payment.Confirm();

    act.Should().Throw<InvalidOperationException>();
  }

  [Fact]
  public void FailThrowsWhenPaymentIsNotPending()
  {
    var payment = CreatePendingPayment();
    payment.Confirm();

    var act = () => payment.Fail();

    act.Should().Throw<InvalidOperationException>();
  }

  [Fact]
  public void FailThrowsWhenPaymentIsAlreadyFailed()
  {
    var payment = CreatePendingPayment();
    payment.Fail();

    var act = () => payment.Fail();

    act.Should().Throw<InvalidOperationException>();
  }
}
