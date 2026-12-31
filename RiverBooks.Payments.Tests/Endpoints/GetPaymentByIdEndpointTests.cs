using System.Security.Claims;
using System.Text.Json;
using Ardalis.Result;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Endpoints;
using RiverBooks.Payments.Tests.Fakes;

namespace RiverBooks.Payments.Tests.Endpoints;

public class GetPaymentByIdEndpointTests
{
  private static readonly PaymentDto Payment = new(
    Guid.NewGuid(), Guid.NewGuid(), 46.75m, Currency.EGP, PaymentMethod.VodafoneCash, PaymentStatus.Pending, DateTimeOffset.UtcNow);

  private static (GetPaymentById Endpoint, DefaultHttpContext HttpContext, MemoryStream ResponseStream)
    BuildEndpoint(Result<PaymentDto> useCaseResult)
  {
    var endpoint = new GetPaymentById(new FakeMediator(_ => useCaseResult));
    var responseStream = new MemoryStream();
    var httpContext = new DefaultHttpContext
    {
      User = new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim("EmailAddress", TestData.UserEmail)]))
    };
    httpContext.Response.Body = responseStream;
    httpContext.RequestServices = TestRequestServices.Build();
    EndpointTestInjection.Inject(endpoint, httpContext,
      typeof(GetPaymentById), typeof(GetPaymentByIdRequest), typeof(PaymentDto));
    return (endpoint, httpContext, responseStream);
  }

  [Fact]
  public async Task ReturnsThePaymentToItsOwnerAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(Result.Success(Payment));

    await endpoint.HandleAsync(new GetPaymentByIdRequest(Payment.PaymentId), CancellationToken.None);

    httpContext.Response.StatusCode.Should().Be(200);
    stream.Position = 0;
    var body = await new StreamReader(stream).ReadToEndAsync();
    var response = JsonSerializer.Deserialize<PaymentDto>(
      body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    response.Should().NotBeNull();
    response!.PaymentId.Should().Be(Payment.PaymentId);
  }

  [Fact]
  public async Task ReturnsTheUpdatedPaymentStatusAsync()
  {
    var paid = Payment with { Status = PaymentStatus.Paid };
    var (endpoint, httpContext, stream) = BuildEndpoint(Result.Success(paid));

    await endpoint.HandleAsync(new GetPaymentByIdRequest(paid.PaymentId), CancellationToken.None);

    stream.Position = 0;
    var body = await new StreamReader(stream).ReadToEndAsync();
    var response = JsonSerializer.Deserialize<PaymentDto>(
      body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    response.Should().NotBeNull();
    response!.Status.Should().Be(PaymentStatus.Paid);
  }

  [Fact]
  public async Task Returns404WhenPaymentDoesNotExistAsync()
  {
    var (endpoint, httpContext, _) = BuildEndpoint(Result.NotFound());
    await endpoint.HandleAsync(new GetPaymentByIdRequest(Guid.NewGuid()), CancellationToken.None);
    httpContext.Response.StatusCode.Should().Be(404);
  }

  [Fact]
  public async Task Returns403WhenTheUserCannotBeResolvedAsync()
  {
    var (endpoint, httpContext, _) = BuildEndpoint(Result.Forbidden());
    await endpoint.HandleAsync(new GetPaymentByIdRequest(Guid.NewGuid()), CancellationToken.None);
    httpContext.Response.StatusCode.Should().Be(403);
  }
}
