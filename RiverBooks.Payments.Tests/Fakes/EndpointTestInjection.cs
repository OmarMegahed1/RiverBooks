using System.Reflection;
using FastEndpoints;
using Microsoft.AspNetCore.Http;

namespace RiverBooks.Payments.Tests.Fakes;

/// <summary>
/// Injects a <see cref="DefaultHttpContext"/> and an <see cref="EndpointDefinition"/>
/// into a FastEndpoints endpoint instance, so endpoint <c>HandleAsync</c> can be
/// invoked outside a request pipeline.
/// </summary>
internal static class EndpointTestInjection
{
  public static void Inject(BaseEndpoint endpoint,
    DefaultHttpContext httpContext,
    Type endpointType,
    Type requestDtoType,
    Type responseDtoType)
  {
    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    typeof(BaseEndpoint).GetProperty("HttpContext", flags)!.SetValue(endpoint, httpContext);
    typeof(BaseEndpoint).GetProperty("Definition", flags)!.SetValue(endpoint,
      new EndpointDefinition(endpointType, requestDtoType, responseDtoType));
  }
}
