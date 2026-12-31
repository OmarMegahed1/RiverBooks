using System.Security.Claims;
using System.Text.Json;
using Ardalis.Result;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Endpoints;
using RiverBooks.Payments.Tests.Fakes;

namespace RiverBooks.Payments.Tests.Endpoints;

public class CreatePaymentEndpointTests
{
  private static readonly Guid PaymentId = Guid.NewGuid();
  private static readonly Guid OrderId = Guid.Parse("44444444-1111-1111-1111-111111111111");

  private static readonly PaymentDto PaymentDto = new(
    PaymentId, OrderId, 46.75m, Currency.EGP, PaymentMethod.Card, PaymentStatus.Pending, DateTimeOffset.UtcNow);

  /// <summary>
  /// Builds the endpoint with a mediator fake whose responder simulates the use case
  /// the endpoint sends, wires an in-memory response body, and returns the endpoint
  /// plus its HTTP context for status-code assertions.
  /// </summary>
  private static (CreatePayment Endpoint, DefaultHttpContext HttpContext, MemoryStream ResponseStream)
    BuildEndpoint(Result<PaymentDto> useCaseResult)
  {
    var endpoint = new CreatePayment(new FakeMediator(_ => useCaseResult));
    var responseStream = new MemoryStream();
    var httpContext = new DefaultHttpContext
    {
      User = new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim("EmailAddress", TestData.UserEmail)]))
    };
    httpContext.Response.Body = responseStream;
    httpContext.RequestServices = TestRequestServices.Build();
    EndpointTestInjection.Inject(endpoint, httpContext,
      typeof(CreatePayment), typeof(CreatePaymentRequest), typeof(CreatePaymentResponse));
    return (endpoint, httpContext, responseStream);
  }

  private static async Task<string> ExecuteAsync(CreatePayment endpoint,
    MemoryStream responseStream)
  {
    await endpoint.HandleAsync(new CreatePaymentRequest(OrderId, PaymentMethod.Card, 46.75m),
      CancellationToken.None);

    responseStream.Position = 0;
    return responseStream.Length > 0
      ? await new StreamReader(responseStream).ReadToEndAsync()
      : string.Empty;
  }

  [Fact]
  public async Task ReturnsCreatedWithThePaymentOnSuccessAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(Result.Success(PaymentDto));

    var body = await ExecuteAsync(endpoint, stream);

    httpContext.Response.StatusCode.Should().Be(201);
    var response = JsonSerializer.Deserialize<CreatePaymentResponse>(
      body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    response.Should().NotBeNull();
    response!.Payment.PaymentId.Should().Be(PaymentId);
    response.Payment.Status.Should().Be(PaymentStatus.Pending);
  }

  [Fact]
  public async Task Returns404WhenOrderIsNotFoundAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(Result.NotFound());
    await ExecuteAsync(endpoint, stream);
    httpContext.Response.StatusCode.Should().Be(404);
  }

  [Fact]
  public async Task Returns403WhenTheUserCannotBeResolvedAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(Result.Forbidden());
    await ExecuteAsync(endpoint, stream);
    httpContext.Response.StatusCode.Should().Be(403);
  }

  [Fact]
  public async Task Returns409WhenOrderIsConfirmedAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(
      Result.Conflict("Order is already confirmed."));
    await ExecuteAsync(endpoint, stream);
    httpContext.Response.StatusCode.Should().Be(409);
  }

  [Fact]
  public async Task Returns409WhenOrderAlreadyHasAPaymentAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(
      Result.Conflict("Order already has a payment."));
    await ExecuteAsync(endpoint, stream);
    httpContext.Response.StatusCode.Should().Be(409);
  }

  [Fact]
  public async Task ReturnsValidationErrorWhenAmountDoesNotMatchAsync()
  {
    var invalid = Result.Invalid(new ValidationError
    {
      Identifier = nameof(CreatePaymentCommand.Amount),
      ErrorMessage = "Amount does not match the order total."
    });
    var (endpoint, httpContext, stream) = BuildEndpoint(invalid);

    var body = await ExecuteAsync(endpoint, stream);

    httpContext.Response.StatusCode.Should().BeOneOf(400, 422);
    body.Should().Contain("order total");
  }
}
