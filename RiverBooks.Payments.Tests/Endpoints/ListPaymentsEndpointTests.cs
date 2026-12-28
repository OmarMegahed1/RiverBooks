using System.Security.Claims;
using System.Text.Json;
using Ardalis.Result;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Endpoints;
using RiverBooks.Payments.Tests.Fakes;

namespace RiverBooks.Payments.Tests.Endpoints;

public class ListPaymentsEndpointTests
{
  private static readonly PaymentDto PaymentA = new(
    Guid.NewGuid(), Guid.NewGuid(), 10m, Currency.EGP, PaymentMethod.Card, PaymentStatus.Pending, DateTimeOffset.UtcNow);
  private static readonly PaymentDto PaymentB = new(
    Guid.NewGuid(), Guid.NewGuid(), 20m, Currency.EGP, PaymentMethod.Fawry, PaymentStatus.Paid, DateTimeOffset.UtcNow);

  private static (ListPayments Endpoint, DefaultHttpContext HttpContext, MemoryStream ResponseStream)
    BuildEndpoint(Result<List<PaymentDto>> useCaseResult)
  {
    var endpoint = new ListPayments(new FakeMediator(_ => useCaseResult));
    var responseStream = new MemoryStream();
    var httpContext = new DefaultHttpContext
    {
      User = new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim("EmailAddress", TestData.UserEmail)]))
    };
    httpContext.Response.Body = responseStream;
    httpContext.RequestServices = TestRequestServices.Build();
    EndpointTestInjection.Inject(endpoint, httpContext,
      typeof(ListPayments), typeof(object), typeof(ListPaymentsResponse));
    return (endpoint, httpContext, responseStream);
  }

  [Fact]
  public async Task ReturnsTheUsersPaymentsAsync()
  {
    var (endpoint, httpContext, stream) = BuildEndpoint(Result.Success(new List<PaymentDto> { PaymentA, PaymentB }));

    await endpoint.HandleAsync(CancellationToken.None);

    httpContext.Response.StatusCode.Should().Be(200);
    stream.Position = 0;
    var body = await new StreamReader(stream).ReadToEndAsync();
    var response = JsonSerializer.Deserialize<ListPaymentsResponse>(
      body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    response.Should().NotBeNull();
    response!.Payments.Should().HaveCount(2);
    response.Payments.Select(p => p.PaymentId)
      .Should().Equal(new[] { PaymentA.PaymentId, PaymentB.PaymentId });
  }

  [Fact]
  public async Task Returns403WhenTheUserCannotBeResolvedAsync()
  {
    var (endpoint, httpContext, _) = BuildEndpoint(Result.Forbidden());
    await endpoint.HandleAsync(CancellationToken.None);
    httpContext.Response.StatusCode.Should().Be(403);
  }
}
