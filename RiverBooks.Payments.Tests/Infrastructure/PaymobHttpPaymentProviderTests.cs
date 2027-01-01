using System.Net;
using System.Text;
using FluentAssertions;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Infrastructure.Providers;

namespace RiverBooks.Payments.Tests.Infrastructure;

public class PaymobHttpPaymentProviderTests
{
  private const string BaseUrl = "https://paymob.test";

  /// <summary>A request captured from the stub handler.</summary>
  private sealed record CapturedRequest(HttpRequestMessage Request, string? Body);

  /// <summary>
  /// Stub <see cref="HttpMessageHandler"/> that records requests and
  /// returns canned responses.
  /// </summary>
  private sealed class StubHttpMessageHandler : HttpMessageHandler
  {
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    public List<CapturedRequest> Requests { get; } = new();

    public void Enqueue(Func<HttpResponseMessage> responseFactory)
    {
      _responses.Enqueue(responseFactory);
    }

    protected override async Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      var body = request.Content is null
        ? null
        : await request.Content.ReadAsStringAsync();
      Requests.Add(new CapturedRequest(request, body));

      var response = _responses.Count > 0
        ? _responses.Dequeue()()
        : new HttpResponseMessage(HttpStatusCode.OK);
      return await Task.FromResult(response);
    }
  }

  /// <summary>
  /// Stub <see cref="HttpMessageHandler"/> that throws when a
  /// request is sent.
  /// </summary>
  private sealed class ThrowingHttpMessageHandler : HttpMessageHandler
  {
    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      throw new HttpRequestException("connection refused");
    }
  }

  /// <summary>
  /// Stub <see cref="HttpMessageHandler"/> that waits for the
  /// cancellation token, simulating an HttpClient timeout.
  /// </summary>
  private sealed class DelayedHttpMessageHandler : HttpMessageHandler
  {
    protected override async Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      await Task.Delay(Timeout.Infinite, cancellationToken);
      return new HttpResponseMessage(HttpStatusCode.OK);
    }
  }

  /// <summary>
  /// Stub <see cref="HttpMessageHandler"/> that answers the first
  /// request with the given response and then waits for the
  /// cancellation token on later requests.
  /// </summary>
  private sealed class FirstResponseThenDelayedHandler : HttpMessageHandler
  {
    private readonly HttpResponseMessage _firstResponse;
    private int _requestCount;

    public FirstResponseThenDelayedHandler(HttpResponseMessage firstResponse)
    {
      _firstResponse = firstResponse;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      if (_requestCount++ == 0)
      {
        return _firstResponse;
      }

      await Task.Delay(Timeout.Infinite, cancellationToken);
      return new HttpResponseMessage(HttpStatusCode.OK);
    }
  }

  private static CreatePaymentDetails BuildDetails()
  {
    return new CreatePaymentDetails(
      Guid.NewGuid(),
      Guid.NewGuid(),
      46.75m,
      Currency.EGP,
      PaymentMethod.Card);
  }

  private static PaymobHttpPaymentProvider BuildProvider(
    HttpMessageHandler handler,
    TimeSpan? httpClientTimeout = null)
  {
    var settings = new PaymobSettings
    {
      BaseUrl = BaseUrl,
      SecretKey = "secret-key",
      ApiKey = "api-key",
      IntegrationIds = new PaymobIntegrationIdSettings
      {
        Card = 123,
        VodafoneCash = 456,
        Fawry = 789
      }
    };
    var httpClient = new HttpClient(handler);
    if (httpClientTimeout is not null)
    {
      httpClient.Timeout = httpClientTimeout.Value;
    }
    return new PaymobHttpPaymentProvider(settings, httpClient);
  }

  private static void EnqueueIntentionCreated(StubHttpMessageHandler handler)
  {
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.Created)
    {
      Content = new StringContent("{\"id\":\"intention_1\",\"status\":\"intended\"}")
    });
  }

  private static void EnqueueAuthToken(StubHttpMessageHandler handler)
  {
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("{\"token\":\"auth-token\"}")
    });
  }

  private static void EnqueueTransaction(StubHttpMessageHandler handler,
    bool pending,
    bool success,
    long amountCents = 4675,
    string currency = "EGP",
    bool isAuth = false,
    bool isCapture = false,
    bool isVoided = false,
    bool isRefunded = false)
  {
    var json = "{\"id\":1,\"pending\":" + (pending ? "true" : "false")
      + ",\"success\":" + (success ? "true" : "false")
      + ",\"is_auth\":" + (isAuth ? "true" : "false")
      + ",\"is_capture\":" + (isCapture ? "true" : "false")
      + ",\"is_void\":" + (isVoided ? "true" : "false")
      + ",\"is_voided\":" + (isVoided ? "true" : "false")
      + ",\"is_refund\":" + (isRefunded ? "true" : "false")
      + ",\"is_refunded\":" + (isRefunded ? "true" : "false")
      + ",\"amount_cents\":" + amountCents
      + ",\"currency\":\"" + currency + "\"}";
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent(json)
    });
  }

  private static void EnqueueTransactionWithoutAmountAndCurrency(StubHttpMessageHandler handler)
  {
    var json = "{\"id\":1,\"pending\":false,\"success\":true}";
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent(json)
    });
  }

  [Fact]
  public async Task CreatePaymentAsyncSendsIntentionRequestWithAmountMethodAndSpecialReferenceAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueIntentionCreated(handler);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(details.PaymentId);
    handler.Requests.Count.Should().Be(1);

    var request = handler.Requests[0].Request;
    request.RequestUri!.ToString().Should().Be($"{BaseUrl}/v1/intention/");
    request.Headers.Authorization!.ToString().Should().Be("Token secret-key");

    var body = handler.Requests[0].Body!;
    body.Should().Contain("\"amount\":4675");
    body.Should().Contain("\"currency\":\"EGP\"");
    body.Should().Contain("\"payment_methods\":[123]");
    body.Should().Contain($"\"special_reference\":\"{details.PaymentId}\"");
  }

  [Theory]
  [InlineData(PaymentMethod.Card, 123)]
  [InlineData(PaymentMethod.VodafoneCash, 456)]
  [InlineData(PaymentMethod.Fawry, 789)]
  public async Task CreatePaymentAsyncUsesTheConfiguredIntegrationIdForTheMethodAsync(
    PaymentMethod method,
    long expectedIntegrationId)
  {
    var handler = new StubHttpMessageHandler();
    EnqueueIntentionCreated(handler);
    var provider = BuildProvider(handler);
    var details = new CreatePaymentDetails(
      Guid.NewGuid(),
      Guid.NewGuid(),
      10m,
      Currency.EGP,
      method);

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    handler.Requests[0].Body.Should().Contain($"\"payment_methods\":[{expectedIntegrationId}]");
  }

  [Fact]
  public async Task CreatePaymentAsyncReturnsErrorWhenPaymobRejectsAsync()
  {
    var handler = new StubHttpMessageHandler();
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.BadRequest)
    {
      Content = new StringContent("{\"error\":\"invalid\"}")
    });
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob rejected the payment (400).");
  }

  [Fact]
  public async Task CreatePaymentAsyncReturnsErrorWhenTheAmountHasMoreThanTwoDecimalPlacesAsync()
  {
    var handler = new StubHttpMessageHandler();
    var provider = BuildProvider(handler);
    var details = new CreatePaymentDetails(
      Guid.NewGuid(),
      Guid.NewGuid(),
      10.005m,
      Currency.EGP,
      PaymentMethod.Card);

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Amount has more than two decimal places.");
    handler.Requests.Count.Should().Be(0);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheAmountHasMoreThanTwoDecimalPlacesAsync()
  {
    var handler = new StubHttpMessageHandler();
    var provider = BuildProvider(handler);
    var details = new CreatePaymentDetails(
      Guid.NewGuid(),
      Guid.NewGuid(),
      10.005m,
      Currency.EGP,
      PaymentMethod.Card);

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Amount has more than two decimal places.");
    handler.Requests.Count.Should().Be(0);
  }

  [Fact]
  public async Task CreatePaymentAsyncReturnsErrorWhenTheIntentionResponseIsMissingIdAsync()
  {
    var handler = new StubHttpMessageHandler();
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.Created)
    {
      Content = new StringContent("{\"status\":\"intended\"}")
    });
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob intention response is invalid.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsConfirmedWhenTheTransactionSucceededAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: true, isCapture: true);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Confirmed);
    handler.Requests.Count.Should().Be(2);

    var authRequest = handler.Requests[0].Request;
    authRequest.RequestUri!.ToString().Should().Be($"{BaseUrl}/api/auth/tokens");
    handler.Requests[0].Body.Should().Contain("\"api_key\":\"api-key\"");

    var inquiryRequest = handler.Requests[1].Request;
    inquiryRequest.RequestUri!.ToString()
      .Should().Be($"{BaseUrl}/api/ecommerce/orders/transaction_inquiry");
    inquiryRequest.Headers.Authorization!.ToString().Should().Be("Bearer auth-token");
    handler.Requests[1].Body.Should().Contain($"\"merchant_order_id\":\"{details.PaymentId}\"");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsPendingWhenTheTransactionOutcomeIsUnknownAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: false);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Pending);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsPendingWhenTheTransactionIsPendingAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: true, success: false);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Pending);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsPendingWhenTheTransactionIsRefundedAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: true, isRefunded: true);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Pending);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsPendingWhenTheTransactionIsVoidedAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: true, isVoided: true);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Pending);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsPendingWhenTheTransactionIsAuthorizedButNotCapturedAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: true, isAuth: true, isCapture: false);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeTrue();
    result.Value.Should().Be(PaymentConfirmation.Pending);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheAuthTokenRequestCannotBeSentAsync()
  {
    var provider = BuildProvider(new ThrowingHttpMessageHandler());
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Could not obtain a Paymob auth token.");
  }

  [Fact]
  public async Task CreatePaymentAsyncReturnsErrorWhenTheIntentionRequestCannotBeSentAsync()
  {
    var handler = new ThrowingHttpMessageHandler();
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob intention request failed.");
  }

  [Fact]
  public async Task CreatePaymentAsyncReturnsErrorWhenTheIntentionRequestTimesOutAsync()
  {
    var handler = new DelayedHttpMessageHandler();
    var provider = BuildProvider(handler, TimeSpan.FromMilliseconds(500));
    var details = BuildDetails();

    var result = await provider.CreatePaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob intention request failed.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheAuthTokenRequestTimesOutAsync()
  {
    var handler = new DelayedHttpMessageHandler();
    var provider = BuildProvider(handler, TimeSpan.FromMilliseconds(500));
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Could not obtain a Paymob auth token.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionInquiryRequestCannotBeSentAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    handler.Enqueue(() => throw new HttpRequestException("connection refused"));
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob transaction inquiry request failed.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionInquiryRequestTimesOutAsync()
  {
    var firstResponse = new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("{\"token\":\"auth-token\"}")
    };
    var handler = new FirstResponseThenDelayedHandler(firstResponse);
    var provider = BuildProvider(handler, TimeSpan.FromMilliseconds(500));
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob transaction inquiry request failed.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncPropagatesCancellationAsync()
  {
    var provider = BuildProvider(new StubHttpMessageHandler());
    var details = BuildDetails();
    using var cts = new CancellationTokenSource();
    cts.Cancel();

    var act = () => provider.ConfirmPaymentAsync(details, cts.Token);

    await act.Should().ThrowAsync<OperationCanceledException>();
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionAmountDoesNotMatchAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: true, amountCents: 9999);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "The Paymob transaction amount does not match the Payment amount.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionCurrencyDoesNotMatchAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransaction(handler, pending: false, success: true, currency: "USD");
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "The Paymob transaction currency does not match the Payment currency.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionIsMissingAmountAndCurrencyAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    EnqueueTransactionWithoutAmountAndCurrency(handler);
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "The Paymob transaction amount does not match the Payment amount.");
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheAuthTokenRequestFailsAsync()
  {
    var handler = new StubHttpMessageHandler();
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Could not obtain a Paymob auth token.");
    handler.Requests.Count.Should().Be(1);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionInquiryRequestFailsAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob rejected the transaction inquiry (500).");
    handler.Requests.Count.Should().Be(2);
  }

  [Fact]
  public async Task ConfirmPaymentAsyncReturnsErrorWhenTheTransactionInquiryResponseIsNotJsonAsync()
  {
    var handler = new StubHttpMessageHandler();
    EnqueueAuthToken(handler);
    handler.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("not json")
    });
    var provider = BuildProvider(handler);
    var details = BuildDetails();

    var result = await provider.ConfirmPaymentAsync(details);

    result.IsSuccess.Should().BeFalse();
    result.Errors.Should().ContainSingle().Which.Should().Be(
      "Paymob transaction inquiry response is not valid JSON.");
  }
}
