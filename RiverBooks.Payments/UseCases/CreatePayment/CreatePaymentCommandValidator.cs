using FluentValidation;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.UseCases.CreatePayment;

public class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
  public CreatePaymentCommandValidator()
  {
    RuleFor(x => x.EmailAddress)
      .NotEmpty()
      .WithMessage("EmailAddress is required.");

    RuleFor(x => x.OrderId)
      .NotEqual(Guid.Empty)
      .WithMessage("OrderId is required.");

    RuleFor(x => x.Method)
      .IsInEnum()
      .WithMessage("Not a valid PaymentMethod.");

    RuleFor(x => x.Amount)
      .GreaterThan(0)
      .WithMessage("Amount must be greater than zero.");
  }
}
