using Ardalis.Result;
using MediatR;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.UseCases.ListPayments;

internal class ListPaymentsForUserHandler :
  IRequestHandler<ListPaymentsForUserCommand, Result<List<PaymentDto>>>
{
  private readonly IMediator _mediator;
  private readonly IPaymentRepository _paymentRepository;

  public ListPaymentsForUserHandler(IMediator mediator,
    IPaymentRepository paymentRepository)
  {
    _mediator = mediator;
    _paymentRepository = paymentRepository;
  }

  public async Task<Result<List<PaymentDto>>> Handle(ListPaymentsForUserCommand command,
    CancellationToken cancellationToken)
  {
    var user = await UserResolution.ResolveAsync(_mediator, command.EmailAddress, cancellationToken);
    if (user is null)
    {
      return Result.Forbidden();
    }

    var payments = await _paymentRepository.ListByUserIdAsync(user.UserId);

    return Result.Success(payments.Select(p => p.ToDto()).ToList());
  }
}
