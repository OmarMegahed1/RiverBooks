using FluentValidation;
using RiverBooks.Payments.Contracts;

namespace RiverBooks.Payments.UseCases.ConfirmPayment;

public class ConfirmPaymentCommandValidator : AbstractValidator<ConfirmPaymentCommand>
{
  public ConfirmPaymentCommandValidator()
  {
    RuleFor(x => x.EmailAddress)
      .NotEmpty()
      .WithMessage("EmailAddress is required.");

    RuleFor(x => x.PaymentId)
      .NotEqual(Guid.Empty)
      .WithMessage("PaymentId is required.");
  }
}
