using Ardalis.Result;
using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Tests.Fakes;
using RiverBooks.Payments.UseCases.GetPayment;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.Tests.UseCases.GetPayment;

public class GetPaymentHandlerTests
{
  [Fact]
  public async Task ReturnsPaymentForItsOwnerAsync()
  {
    var payment = Payment.Factory.Create(
      Guid.NewGuid(), TestData.DefaultUserId, 46.75m, PaymentMethod.VodafoneCash);

    var repository = new FakePaymentRepository();
    await repository.AddAsync(payment);
    var handler = new GetPaymentHandler(
      TestData.BuildMediator(new UserDetails(TestData.DefaultUserId, TestData.UserEmail), order: null),
      repository);

    var result = await handler.Handle(
      new GetPaymentByIdCommand(TestData.UserEmail, payment.Id), CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.PaymentId.Should().Be(payment.Id);
    result.Value.Status.Should().Be(PaymentStatus.Pending);
    result.Value.Currency.Should().Be(Currency.EGP);
  }

  [Fact]
  public async Task ReturnsNotFoundWhenPaymentDoesNotExistAsync()
  {
    var handler = new GetPaymentHandler(
      TestData.BuildMediator(new UserDetails(TestData.DefaultUserId, TestData.UserEmail), order: null),
      new FakePaymentRepository());

    var result = await handler.Handle(
      new GetPaymentByIdCommand(TestData.UserEmail, Guid.NewGuid()), CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.NotFound);
  }

  [Fact]
  public async Task ReturnsForbiddenWhenPaymentBelongsToAnotherUserAsync()
  {
    var payment = Payment.Factory.Create(
      Guid.NewGuid(), Guid.NewGuid(), 12m, PaymentMethod.Card);
    var repository = new FakePaymentRepository();
    await repository.AddAsync(payment);
    var handler = new GetPaymentHandler(
      TestData.BuildMediator(new UserDetails(TestData.DefaultUserId, TestData.UserEmail), order: null),
      repository);

    var result = await handler.Handle(
      new GetPaymentByIdCommand(TestData.UserEmail, payment.Id), CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Forbidden);
  }
}
