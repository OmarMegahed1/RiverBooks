using Ardalis.Result;
using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Tests.Fakes;
using RiverBooks.Payments.UseCases.ConfirmPayment;
using RiverBooks.Payments.UseCases.GetPayment;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.Tests.UseCases.ConfirmPayment;

public class ConfirmPaymentHandlerTests
{
  private static readonly Guid OrderId = Guid.NewGuid();

  private static Payment CreatePendingPayment(Guid? userId = null)
  {
    return Payment.Create(OrderId,
      userId ?? TestData.DefaultUserId,
      46.75m,
      PaymentMethod.Card);
  }

  private sealed class Fixture
  {
    public FakeMediator Mediator = null!;
    public FakePaymentRepository Repository = null!;
    public FakePaymentProvider Provider = null!;
    public ConfirmPaymentHandler Handler = null!;
  }

  private static async Task<Fixture> BuildAsync(
    UserDetails? user,
    Payment? existingPayment = null)
  {
    var mediator = TestData.BuildMediator(user, null);
    var repository = new FakePaymentRepository();
    var provider = new FakePaymentProvider();

    if (existingPayment is not null)
    {
      await repository.AddAsync(existingPayment);
    }

    var handler = new ConfirmPaymentHandler(mediator, repository, provider);
    return new Fixture
    {
      Mediator = mediator,
      Repository = repository,
      Provider = provider,
      Handler = handler
    };
  }

  [Fact]
  public async Task ConfirmsPaymentAndPublishesConfirmedEventWhenProviderConfirmsAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.PaymentId.Should().Be(payment.Id);
    result.Value.OrderId.Should().Be(OrderId);
    result.Value.Status.Should().Be(PaymentStatus.Paid);

    fixture.Provider.ConfirmCallCount.Should().Be(1);
    (await fixture.Repository.GetByIdAsync(payment.Id))!.Status
      .Should().Be(PaymentStatus.Paid);

    var notifications = fixture.Mediator.PublishedNotifications;
    notifications.Should().ContainSingle();
    var @event = notifications[0];
    @event.Should().BeOfType<OrderPaymentConfirmedIntegrationEvent>();
    var confirmed = (OrderPaymentConfirmedIntegrationEvent) @event;
    confirmed.PaymentId.Should().Be(payment.Id);
    confirmed.OrderId.Should().Be(OrderId);
  }

  [Fact]
  public async Task FailsPaymentAndPublishesFailedEventWhenProviderDeclinesAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);
    fixture.Provider.ConfirmOutcome = PaymentConfirmation.Declined;

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeTrue();
    result.Value.Status.Should().Be(PaymentStatus.Failed);

    fixture.Provider.ConfirmCallCount.Should().Be(1);
    (await fixture.Repository.GetByIdAsync(payment.Id))!.Status
      .Should().Be(PaymentStatus.Failed);

    var notifications = fixture.Mediator.PublishedNotifications;
    notifications.Should().ContainSingle();
    var @event = notifications[0];
    @event.Should().BeOfType<OrderPaymentFailedIntegrationEvent>();
    var failed = (OrderPaymentFailedIntegrationEvent) @event;
    failed.PaymentId.Should().Be(payment.Id);
    failed.OrderId.Should().Be(OrderId);
  }

  [Fact]
  public async Task LeavesPaymentPendingAndReturnsErrorWhenProviderHasNoReliableAnswerAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);
    fixture.Provider.ConfirmError = true;

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Error);
    (await fixture.Repository.GetByIdAsync(payment.Id))!.Status
      .Should().Be(PaymentStatus.Pending);
    fixture.Mediator.PublishedNotifications.Should().BeEmpty();
  }

  [Fact]
  public async Task LeavesPaymentPendingAndReturnsErrorWhenProviderReportsPendingAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);
    fixture.Provider.ConfirmOutcome = PaymentConfirmation.Pending;

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Error);
    (await fixture.Repository.GetByIdAsync(payment.Id))!.Status
      .Should().Be(PaymentStatus.Pending);
    fixture.Mediator.PublishedNotifications.Should().BeEmpty();
  }

  [Fact]
  public async Task DoesNotPublishIntegrationEventWhenSavingFailsAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);
    fixture.Repository.ThrowOnNextSaveChangesException = new InvalidOperationException("db unavailable");

    var act = () => fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    await act.Should().ThrowAsync<InvalidOperationException>();
    fixture.Mediator.PublishedNotifications.Should().BeEmpty();
  }

  [Fact]
  public async Task ReturnsNotFoundWhenPaymentDoesNotExistAsync()
  {
    var fixture = await BuildAsync(user: TestData.DefaultUser);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, Guid.NewGuid()),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.NotFound);
  }

  [Fact]
  public async Task ReturnsNotFoundWhenPaymentIsOwnedByAnotherUserAsync()
  {
    var payment = CreatePendingPayment(userId: Guid.NewGuid());
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.NotFound);
    fixture.Provider.ConfirmCallCount.Should().Be(0);
  }

  [Fact]
  public async Task ReturnsForbiddenWhenUserCannotBeResolvedAsync()
  {
    var fixture = await BuildAsync(user: null);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, Guid.NewGuid()),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Forbidden);
  }

  [Fact]
  public async Task ReturnsConflictWhenPaymentIsAlreadyConfirmedAsync()
  {
    var payment = CreatePendingPayment();
    payment.Confirm();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Conflict);
    fixture.Provider.ConfirmCallCount.Should().Be(0);
  }

  [Fact]
  public async Task ReturnsConflictWhenPaymentIsAlreadyFailedAsync()
  {
    var payment = CreatePendingPayment();
    payment.Fail();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    result.IsSuccess.Should().BeFalse();
    result.Status.Should().Be(ResultStatus.Conflict);
    fixture.Provider.ConfirmCallCount.Should().Be(0);
  }

  [Fact]
  public async Task ConfirmedPaymentIsVisibleThroughGetPaymentByIdAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);
    result.IsSuccess.Should().BeTrue();

    var getHandler = new GetPaymentHandler(fixture.Mediator, fixture.Repository);
    var getResult = await getHandler.Handle(
      new GetPaymentByIdCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    getResult.IsSuccess.Should().BeTrue();
    getResult.Value.Status.Should().Be(PaymentStatus.Paid);
  }

  [Fact]
  public async Task FailedPaymentIsVisibleThroughGetPaymentByIdAsync()
  {
    var payment = CreatePendingPayment();
    var fixture = await BuildAsync(user: TestData.DefaultUser, existingPayment: payment);
    fixture.Provider.ConfirmOutcome = PaymentConfirmation.Declined;

    var result = await fixture.Handler.Handle(
      new ConfirmPaymentCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);
    result.IsSuccess.Should().BeTrue();

    var getHandler = new GetPaymentHandler(fixture.Mediator, fixture.Repository);
    var getResult = await getHandler.Handle(
      new GetPaymentByIdCommand(TestData.UserEmail, payment.Id),
      CancellationToken.None);

    getResult.IsSuccess.Should().BeTrue();
    getResult.Value.Status.Should().Be(PaymentStatus.Failed);
  }
}
