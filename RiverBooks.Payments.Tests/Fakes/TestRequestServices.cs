using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RiverBooks.Payments.Tests.Fakes;

/// <summary>
/// In-memory request services for endpoint tests: enough to execute the
/// minimal-API results produced by the Result error branches (including
/// Results.Forbid, which requires a registered authentication scheme).
/// </summary>
internal static class TestRequestServices
{
  public static IServiceProvider Build()
  {
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddAuthentication(options =>
      {
        options.DefaultScheme = TestAuthHandler.SchemeName;
        options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
        options.DefaultForbidScheme = TestAuthHandler.SchemeName;
      })
      .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
    services.AddSingleton(new Microsoft.AspNetCore.Http.Json.JsonOptions());
    services.AddOptions();
    return services.BuildServiceProvider();
  }
}
