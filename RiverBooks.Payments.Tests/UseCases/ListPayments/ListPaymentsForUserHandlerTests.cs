using Ardalis.Result;
using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Tests.Fakes;
using RiverBooks.Payments.UseCases.ListPayments;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.Tests.UseCases.ListPayments;

public class ListPaymentsForUserHandlerTests
{
  [Fact]
  public async Task ReturnsOnlyTheAuthenticatedUsersPaymentsAsync()
  {
    var mine = Payment.Factory.Create(
      Guid.NewGuid(), TestData.DefaultUserId, 10m, PaymentMethod.Card);
    var theirs = Payment.Factory.Create(
      Guid.NewGuid(), Guid.NewGuid(), 5m, PaymentMethod.Fawry);

    var repository = new FakePaymentRepository();
    await repository.AddAsync(theirs);
    await repository.AddAsync(mine);
    var mediator = TestData.BuildMediator(
      new UserDetails(TestData.DefaultUserId, TestData.UserEmail), order: null);
    var handler = new ListPaymentsForUserHandler(mediator, repository);

    var result = await handler.Handle(
      new ListPaymentsForUserCommand(TestData.UserEmail), CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().ContainSingle();
    result.Value[0].PaymentId.Should().Be(mine.Id);
  }

  [Fact]
  public async Task ReturnsEmptyListWhenTheUserHasNoPaymentsAsync()
  {
    var repository = new FakePaymentRepository();
    var mediator = TestData.BuildMediator(
      new UserDetails(TestData.DefaultUserId, TestData.UserEmail), order: null);
    var handler = new ListPaymentsForUserHandler(mediator, repository);

    var result = await handler.Handle(
      new ListPaymentsForUserCommand(TestData.UserEmail), CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().BeEmpty();
  }

  [Fact]
  public async Task ReturnsForbiddenWhenUserDoesNotExistAsync()
  {
    var handler = new ListPaymentsForUserHandler(
      TestData.BuildMediator(user: null, order: null), new FakePaymentRepository());

    var result = await handler.Handle(
      new ListPaymentsForUserCommand(TestData.UserEmail), CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Forbidden);
  }
}
