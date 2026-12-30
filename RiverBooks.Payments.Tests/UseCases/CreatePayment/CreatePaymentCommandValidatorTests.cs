using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.UseCases.CreatePayment;

namespace RiverBooks.Payments.Tests.UseCases.CreatePayment;

public class CreatePaymentCommandValidatorTests
{
  [Fact]
  public void RejectsInvalidPaymentMethod()
  {
    var validator = new CreatePaymentCommandValidator();
    var command = new CreatePaymentCommand(
      "user@example.com",
      Guid.NewGuid(),
      (PaymentMethod)999,
      46.75m);

    var result = validator.Validate(command);

    result.Errors.Should().ContainSingle();
    result.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(CreatePaymentCommand.Method));
    result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Not a valid PaymentMethod.");
  }
}
