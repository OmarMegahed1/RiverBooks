using Ardalis.Result;
using MediatR;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.UseCases.ConfirmPayment;

internal class ConfirmPaymentHandler :
  IRequestHandler<ConfirmPaymentCommand, Result<PaymentDto>>
{
  private readonly IMediator _mediator;
  private readonly IPaymentRepository _paymentRepository;
  private readonly IPaymentProvider _paymentProvider;

  public ConfirmPaymentHandler(IMediator mediator,
    IPaymentRepository paymentRepository,
    IPaymentProvider paymentProvider)
  {
    _mediator = mediator;
    _paymentRepository = paymentRepository;
    _paymentProvider = paymentProvider;
  }

  public async Task<Result<PaymentDto>> Handle(ConfirmPaymentCommand command,
    CancellationToken cancellationToken)
  {
    var user = await UserResolution.ResolveAsync(_mediator, command.EmailAddress, cancellationToken);
    if (user is null)
    {
      return Result.Forbidden();
    }

    var payment = await _paymentRepository.GetByIdAsync(command.PaymentId);

    // A missing Payment and a Payment owned by another User are both
    // NotFound: the outcome is not revealed.
    if (payment is null || payment.UserId != user.UserId)
    {
      return Result.NotFound();
    }

    // Only Pending Payments can transition; Paid and Failed are final.
    if (payment.Status != PaymentStatus.Pending)
    {
      return Result.Conflict(payment.Status == PaymentStatus.Paid
        ? Constants.PAYMENT_ALREADY_CONFIRMED
        : Constants.PAYMENT_ALREADY_FINALIZED);
    }

    var providerResult = await _paymentProvider.ConfirmPaymentAsync(
      payment.ToCreatePaymentDetails(),
      cancellationToken);
    if (!providerResult.IsSuccess)
    {
      // No reliable outcome from the provider: the Payment stays Pending.
      return Result.Error(Constants.PROVIDER_COULD_NOT_CONFIRM);
    }

    switch (providerResult.Value)
    {
      case PaymentConfirmation.Confirmed:
        payment.Confirm();
        break;
      case PaymentConfirmation.Declined:
        payment.Fail();
        break;
      case PaymentConfirmation.Pending:
        // The provider has not decided yet: the Payment stays Pending.
        return Result.Error(Constants.PROVIDER_COULD_NOT_CONFIRM);
    }

    await _paymentRepository.SaveChangesAsync();

    // Publish after saving, so a listener (e.g. OrderProcessing moving the
    // Order to Confirmed) sees a persisted Payment.
    await _mediator.Publish(payment.Status == PaymentStatus.Paid
      ? new OrderPaymentConfirmedIntegrationEvent(payment.Id, payment.OrderId)
      : new OrderPaymentFailedIntegrationEvent(payment.Id, payment.OrderId));

    return Result.Success(payment.ToDto());
  }
}
