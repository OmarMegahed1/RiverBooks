using Ardalis.Result;
using MediatR;
using RiverBooks.OrderProcessing.Interfaces;
using RiverBooks.Users.Contracts;

namespace RiverBooks.OrderProcessing.Endpoints;

internal class ListOrdersForUserQueryHandler :
  IRequestHandler<ListOrdersForUserQuery,
  Result<List<OrderSummary>>>
{
  private readonly IOrderRepository _orderRepository;
  private readonly IMediator _mediator;

  public ListOrdersForUserQueryHandler(IOrderRepository orderRepository,
    IMediator mediator)
  {
    _orderRepository = orderRepository;
    _mediator = mediator;
  }

  public async Task<Result<List<OrderSummary>>> Handle(ListOrdersForUserQuery request, CancellationToken cancellationToken)
  {
    var userResult = await _mediator.Send(
      new UserDetailsByEmailQuery(request.EmailAddress),
      cancellationToken);

    if (!userResult.IsSuccess)
    {
      return Result.Unauthorized();
    }

    var orders = await _orderRepository.ListByUserIdAsync(userResult.Value.UserId);

    var summaries = orders.Select(o => new OrderSummary
    {
      DateCreated = o.DateCreated,
      OrderId = o.Id,
      UserId = o.UserId,
      Total = o.OrderItems.Sum(oi => oi.UnitPrice * oi.Quantity)
    })
      .ToList();

    return summaries;
  }
}
