using Ardalis.Result;
using MediatR;

namespace RiverBooks.Payments.Contracts;

public record CreatePaymentCommand(string EmailAddress,
  Guid OrderId,
  PaymentMethod Method,
  decimal Amount) :
  IRequest<Result<PaymentDto>>;
