using Ardalis.Result;
using MediatR;
using OrderProcessing.Contracts;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Domain;
using RiverBooks.Payments.Interfaces;
using RiverBooks.Users.Contracts;

namespace RiverBooks.Payments.UseCases.CreatePayment;

internal class CreatePaymentHandler :
  IRequestHandler<CreatePaymentCommand, Result<PaymentDto>>
{
  private readonly IMediator _mediator;
  private readonly IPaymentRepository _paymentRepository;
  private readonly IPaymentProvider _paymentProvider;

  public CreatePaymentHandler(IMediator mediator,
    IPaymentRepository paymentRepository,
    IPaymentProvider paymentProvider)
  {
    _mediator = mediator;
    _paymentRepository = paymentRepository;
    _paymentProvider = paymentProvider;
  }

  public async Task<Result<PaymentDto>> Handle(CreatePaymentCommand command,
    CancellationToken cancellationToken)
  {
    // Resolve the authenticated User from the EmailAddress claim.
    var userResult = await _mediator.Send(
      new UserDetailsByEmailQuery(command.EmailAddress),
      cancellationToken);
    if (!userResult.IsSuccess)
    {
      return Result.Forbidden();
    }

    var orderResult = await _mediator.Send(
      new GetOrderByIdQuery(command.OrderId),
      cancellationToken);
    if (!orderResult.IsSuccess)
    {
      return Result.NotFound();
    }

    var order = orderResult.Value;

    // Ownership check before any other check so a foreign Order neither
    // reveals its state nor its total.
    if (order.UserId != userResult.Value.UserId)
    {
      return Result.Forbidden();
    }

    if (order.Status == OrderStatus.Confirmed)
    {
      return Result.Conflict("Order is already confirmed.");
    }

    if (await _paymentRepository.GetByOrderIdAsync(command.OrderId) is not null)
    {
      return Result.Conflict("Order already has a payment.");
    }

    if (command.Amount != order.Total)
    {
      var validationError = new ValidationError
      {
        Identifier = nameof(command.Amount),
        ErrorMessage = "Amount does not match the order total."
      };
      return Result.Invalid(validationError);
    }

    var payment = Payment.Factory.Create(command.OrderId,
      userResult.Value.UserId,
      command.Amount,
      command.Method);

    // Ask the provider to initiate the payment before persisting ours.
    var providerResult = await _paymentProvider.CreatePaymentAsync(payment.Id,
      cancellationToken);
    if (!providerResult.IsSuccess)
    {
      return Result.Error("Payment provider rejected the payment.");
    }

    await _paymentRepository.AddAsync(payment);
    try
    {
      await _paymentRepository.SaveChangesAsync();
    }
    catch (PaymentAlreadyExistsException)
    {
      // The persistence layer lost a race on the unique index over
      // OrderId: another request created the Payment for this Order
      // in between our check and our save.
      return Result.Conflict("Order already has a payment.");
    }

    return Result.Success(payment.ToDto());
  }
}
