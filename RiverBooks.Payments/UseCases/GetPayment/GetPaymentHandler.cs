using Ardalis.Result;
using MediatR;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.UseCases.GetPayment;

internal class GetPaymentHandler :
  IRequestHandler<GetPaymentByIdCommand, Result<PaymentDto>>
{
  private readonly IMediator _mediator;
  private readonly IPaymentRepository _paymentRepository;

  public GetPaymentHandler(IMediator mediator,
    IPaymentRepository paymentRepository)
  {
    _mediator = mediator;
    _paymentRepository = paymentRepository;
  }

  public async Task<Result<PaymentDto>> Handle(GetPaymentByIdCommand command,
    CancellationToken cancellationToken)
  {
    var user = await UserResolution.ResolveAsync(_mediator, command.EmailAddress, cancellationToken);
    if (user is null)
    {
      return Result.Forbidden();
    }

    var payment = await _paymentRepository.GetByIdAsync(command.PaymentId);

    // A Payment belongs to its Order's User; only that User may view it.
    if (payment is null)
    {
      return Result.NotFound();
    }

    if (payment.UserId != user.UserId)
    {
      return Result.Forbidden();
    }

    return Result.Success(payment.ToDto());
  }
}
