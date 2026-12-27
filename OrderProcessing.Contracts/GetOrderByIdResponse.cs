namespace OrderProcessing.Contracts;

public record GetOrderByIdResponse(Guid OrderId, Guid UserId, decimal Total, OrderStatus Status);
