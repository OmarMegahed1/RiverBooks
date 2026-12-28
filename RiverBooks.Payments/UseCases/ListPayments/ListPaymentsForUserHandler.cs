using Ardalis.Result;
using MediatR;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Interfaces;
using RiverBooks.Users.Contracts;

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
    var userResult = await _mediator.Send(
      new UserDetailsByEmailQuery(command.EmailAddress),
      cancellationToken);
    if (!userResult.IsSuccess)
    {
      return Result.Forbidden();
    }

    var payments = await _paymentRepository.ListByUserIdAsync(userResult.Value.UserId);

    return Result.Success(payments.Select(p => p.ToDto()).ToList());
  }
}
