using Ardalis.Result;
using MediatR;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Interfaces;

namespace RiverBooks.OrderProcessing.Integrations;

internal class GetOrderByIdQueryHandler :
  IRequestHandler<GetOrderByIdQuery, Result<GetOrderByIdResponse>>
{
  private readonly IOrderRepository _orderRepository;

  public GetOrderByIdQueryHandler(IOrderRepository orderRepository)
  {
    _orderRepository = orderRepository;
  }

  public async Task<Result<GetOrderByIdResponse>> Handle(GetOrderByIdQuery request,
    CancellationToken cancellationToken)
  {
    var order = await _orderRepository.GetByIdAsync(request.OrderId);

    if (order is null)
    {
      return Result.NotFound();
    }

    return new GetOrderByIdResponse(order.Id, order.UserId, order.Total, order.Status);
  }
}
