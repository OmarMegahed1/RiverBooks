using Ardalis.Result;
using MediatR;

namespace OrderProcessing.Contracts;

public record GetOrderByIdQuery(Guid OrderId) : IRequest<Result<GetOrderByIdResponse>>;
