using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Ardalis.Result;
using FastEndpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Endpoints;
using RiverBooks.OrderProcessing.Tests.Fakes;

namespace RiverBooks.OrderProcessing.Tests.Endpoints;

public class ListOrdersForUserEndpointTests
{
  [Fact]
  public async Task ReturnsOrderStatusForEachOrderAsync()
  {
    var orders = new List<OrderSummary>
    {
      new() { OrderId = Guid.NewGuid(), UserId = Guid.NewGuid(), Total = 46.75m, Status = OrderStatus.Pending },
      new() { OrderId = Guid.NewGuid(), UserId = Guid.NewGuid(), Total = 12.00m, Status = OrderStatus.Confirmed }
    };

    var endpoint = new ListOrdersForUser(new FakeMediator(_ => Result.Success(orders)));
    var responseStream = new MemoryStream();
    var httpContext = CreateRequestHttpContext(responseStream);
    InjectRequestContext(endpoint, httpContext);

    await endpoint.HandleAsync(CancellationToken.None);

    responseStream.Length.Should().BeGreaterThan(0, $"response length was {responseStream.Length}");
    responseStream.Position = 0;
    var body = await new StreamReader(responseStream).ReadToEndAsync();
    var response = JsonSerializer.Deserialize<ListOrdersForUserResponse>(
      body, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    response.Should().NotBeNull();
    response!.Orders.Select(o => o.Status).Should().Equal(OrderStatus.Pending, OrderStatus.Confirmed);
  }

  /// <summary>
  /// FastEndpoints does not expose a public way to invoke an endpoint's HandleAsync outside
  /// a request pipeline, so the HTTP context is injected through the endpoint's framework
  /// property to reach the response serialization seam.
  /// </summary>
  private static DefaultHttpContext CreateRequestHttpContext(MemoryStream responseStream)
  {
    var httpContext = new DefaultHttpContext();
    httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
      [new Claim("EmailAddress", "user@example.com")]));
    httpContext.Response.Body = responseStream;
    return httpContext;
  }

  private static void InjectRequestContext(ListOrdersForUser endpoint, DefaultHttpContext httpContext)
  {
    var endpointFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    typeof(BaseEndpoint).GetProperty("HttpContext", endpointFlags)!
      .SetValue(endpoint, httpContext);
    typeof(BaseEndpoint).GetProperty("Definition", endpointFlags)!
      .SetValue(endpoint, new EndpointDefinition(
        typeof(ListOrdersForUser), typeof(object), typeof(ListOrdersForUserResponse)));
  }
}
