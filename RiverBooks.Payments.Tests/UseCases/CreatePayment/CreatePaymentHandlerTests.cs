using Ardalis.Result;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OrderProcessing.Contracts;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Tests.Fakes;
using RiverBooks.Payments.UseCases.CreatePayment;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.Tests.UseCases.CreatePayment;

public class CreatePaymentHandlerTests
{
  private static readonly Guid OrderId = Guid.Parse("22222222-1111-1111-1111-111111111111");
  private static readonly decimal OrderTotal = 46.75m;

  private static (FakeMediator Mediator, FakePaymentRepository Repository, FakePaymentProvider Provider, CreatePaymentHandler Handler)
    Build(GetOrderByIdResponse? order, UserDetails? user = null)
  {
    var mediator = TestData.BuildMediator(user, order);
    var repository = new FakePaymentRepository();
    var provider = new FakePaymentProvider();
    var handler = new CreatePaymentHandler(mediator, repository, provider);
    return (mediator, repository, provider, handler);
  }

  [Fact]
  public async Task CreatesPendingPaymentForOwnedOrderWithMatchingTotalAsync()
  {
    var (mediator, repository, provider, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.PaymentId.Should().NotBeEmpty();
    result.Value.OrderId.Should().Be(OrderId);
    result.Value.Amount.Should().Be(OrderTotal);
    result.Value.Method.Should().Be(PaymentMethod.Card);
    result.Value.Status.Should().Be(PaymentStatus.Pending);
    result.Value.Currency.Should().Be(Currency.EGP);
    provider.CallCount.Should().Be(1);
    (await repository.GetByOrderIdAsync(OrderId)).Should().NotBeNull();
  }

  [Fact]
  public async Task ReturnsNotFoundWhenOrderDoesNotExistAsync()
  {
    var (_, _, _, handler) = Build(order: null, user: TestData.DefaultUser);

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.NotFound);
  }

  [Fact]
  public async Task ReturnsForbiddenWhenUserDoesNotExistAsync()
  {
    var (_, _, _, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: null);

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Forbidden);
  }

  [Fact]
  public async Task ReturnsForbiddenWhenOrderIsOwnedByAnotherUserAsync()
  {
    var otherUser = Guid.NewGuid();
    var (_, _, _, handler) = Build(
      new GetOrderByIdResponse(OrderId, otherUser, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Forbidden);
  }

  [Fact]
  public async Task ReturnsConflictWhenOrderIsAlreadyConfirmedAsync()
  {
    var (_, repository, _, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Confirmed),
      user: TestData.DefaultUser);

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Conflict);
    (await repository.GetByOrderIdAsync(OrderId)).Should().BeNull();
  }

  [Fact]
  public async Task ReturnsConflictWhenOrderAlreadyHasAPaymentAsync()
  {
    var (_, repository, _, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);

    // A Payment for this Order already exists.
    var existing = Payment.Factory.Create(OrderId, TestData.DefaultUserId, OrderTotal, PaymentMethod.Card);
    await repository.AddAsync(existing);
    await repository.SaveChangesAsync();

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Conflict);
  }

  [Fact]
  public async Task ReturnsConflictWhenSaveCollidesOnTheOrderIndexAsync()
  {
    var (_, repository, _, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);
    repository.ThrowOnNextSaveChanges = true;

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Conflict);
  }

  [Fact]
  public async Task PropagatesUnrelatedSaveChangesFailuresAsync()
  {
    var (_, repository, _, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);
    repository.ThrowOnNextSaveChangesException = new DbUpdateException("connection failure");

    var act = () => handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    await act.Should().ThrowAsync<DbUpdateException>();
  }

  [Fact]
  public async Task ReturnsInvalidWhenAmountDoesNotMatchOrderTotalAsync()
  {
    var (_, _, provider, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, 99m),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Invalid);
    result.ValidationErrors.Should().ContainSingle()
      .Which.Identifier.Should().Be(nameof(CreatePaymentCommand.Amount));
    result.ValidationErrors.Should().ContainSingle()
      .Which.ErrorMessage.Should().Contain("order total");
    provider.CallCount.Should().Be(0);
  }

  [Fact]
  public async Task ReturnsErrorWhenProviderRejectsAsync()
  {
    var (_, repository, provider, handler) = Build(
      new GetOrderByIdResponse(OrderId, TestData.DefaultUserId, OrderTotal, OrderStatus.Pending),
      user: TestData.DefaultUser);
    provider.Fail = true;

    var result = await handler.Handle(
      new CreatePaymentCommand(TestData.UserEmail, OrderId, PaymentMethod.Card, OrderTotal),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Error);
    (await repository.GetByOrderIdAsync(OrderId)).Should().BeNull();
  }
}
