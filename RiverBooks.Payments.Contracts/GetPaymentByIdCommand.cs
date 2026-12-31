using Ardalis.Result;
using MediatR;

namespace RiverBooks.Payments.Contracts;

public record GetPaymentByIdCommand(string EmailAddress, Guid PaymentId) :
  IRequest<Result<PaymentDto>>;
