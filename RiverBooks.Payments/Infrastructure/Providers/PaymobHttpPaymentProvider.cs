using System.Text;
using System.Text.Json;
using Ardalis.Result;
using RiverBooks.Payments.Contracts;
using RiverBooks.Payments.Interfaces;

namespace RiverBooks.Payments.Infrastructure.Providers;

/// <summary>
/// Paymob HTTP-client implementation of <see cref="IPaymentProvider"/>.
/// Settings (base URL, secret key, API key and integration IDs) come from
/// configuration; no credentials are hard-coded.
/// The Transaction Inquiry outcome is mapped conservatively: only a
/// transaction that succeeded, was captured (is_capture), and was not
/// voided or refunded is Confirmed; anything else is Pending, because
/// Paymob's Transaction Inquiry exposes no decline signal.
/// </summary>
internal class PaymobHttpPaymentProvider : IPaymentProvider
{
  private const string IntentionEndpointPath = "v1/intention/";
  private const string AuthTokenEndpointPath = "api/auth/tokens";
  private const string TransactionInquiryEndpointPath = "api/ecommerce/orders/transaction_inquiry";

  private readonly PaymobSettings _settings;
  private readonly HttpClient _httpClient;

  public PaymobHttpPaymentProvider(PaymobSettings settings, HttpClient httpClient)
  {
    _settings = settings;
    _httpClient = httpClient;
  }

  public async Task<Result<Guid>> CreatePaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    if (!TryAmountInCents(details.Amount, out var amountCents))
    {
      return Result<Guid>.Error("Amount has more than two decimal places.");
    }

    var integrationId = _settings.IntegrationIds.IntegrationIdFor(details.Method);

    // Create Intention: POST {BaseUrl}/v1/intention/ with the secret key
    // ("Authorization: Token ..."). The PaymentId is sent as the
    // special_reference so the transaction can later be found by it.
    using var request = new HttpRequestMessage(HttpMethod.Post,
      new Uri(new Uri(_settings.BaseUrl), IntentionEndpointPath));
    request.Headers.Add("Authorization", $"Token {_settings.SecretKey}");
    request.Content = new StringContent(
      JsonSerializer.Serialize(new
      {
        amount = amountCents,
        currency = details.Currency.ToString(),
        payment_methods = new[] { integrationId },
        special_reference = details.PaymentId.ToString()
      }), Encoding.UTF8, "application/json");

    var parseResult = await SendAndParseJsonAsync(
      request,
      cancellationToken,
      statusCode => $"Paymob rejected the payment ({statusCode}).",
      "Paymob intention response is invalid.",
      "Paymob intention request failed.");
    if (!parseResult.IsSuccess)
    {
      return Result<Guid>.Error(parseResult.Errors.First());
    }

    using var document = parseResult.Value;
    if (!document.RootElement.TryGetProperty("id", out _))
    {
      return Result<Guid>.Error("Paymob intention response is invalid.");
    }

    // The created Payment is identified by its local id; the Paymob
    // intention id is not part of v1's contract.
    return Result.Success(details.PaymentId);
  }

  public async Task<Result<PaymentConfirmation>> ConfirmPaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    if (!TryAmountInCents(details.Amount, out var expectedAmountCents))
    {
      return Result<PaymentConfirmation>.Error("Amount has more than two decimal places.");
    }

    // The Transaction Inquiry is authenticated with a bearer token
    // obtained from the API key.
    string? authToken = await GetAuthTokenAsync(cancellationToken);

    if (authToken is null)
    {
      return Result<PaymentConfirmation>.Error(
        "Could not obtain a Paymob auth token.");
    }

    // Transaction Inquiry by merchant order ID (the special_reference
    // sent at creation).
    using var request = new HttpRequestMessage(HttpMethod.Post,
      new Uri(new Uri(_settings.BaseUrl), TransactionInquiryEndpointPath));
    request.Headers.Add("Authorization", $"Bearer {authToken}");
    request.Content = new StringContent(
      JsonSerializer.Serialize(new { merchant_order_id = details.PaymentId.ToString() }),
      Encoding.UTF8,
      "application/json");

    var parseResult = await SendAndParseJsonAsync(
      request,
      cancellationToken,
      statusCode => $"Paymob rejected the transaction inquiry ({statusCode}).",
      "Paymob transaction inquiry response is not valid JSON.",
      "Paymob transaction inquiry request failed.");
    if (!parseResult.IsSuccess)
    {
      return Result<PaymentConfirmation>.Error(parseResult.Errors.First());
    }

    using var document = parseResult.Value;
    var root = document.RootElement;

    // The transaction must match the Payment being confirmed: the
    // amount and currency are required, and must be equal.
    if (!root.TryGetProperty("amount_cents", out var amountElement)
      || amountElement.ValueKind != JsonValueKind.Number
      || !amountElement.TryGetInt64(out var transactionAmountCents)
      || transactionAmountCents != expectedAmountCents)
    {
      return Result<PaymentConfirmation>.Error(
        "The Paymob transaction amount does not match the Payment amount.");
    }

    if (!root.TryGetProperty("currency", out var currencyElement)
      || currencyElement.ValueKind != JsonValueKind.String
      || currencyElement.GetString() != details.Currency.ToString())
    {
      return Result<PaymentConfirmation>.Error(
        "The Paymob transaction currency does not match the Payment currency.");
    }

    if (IsTrue(root, "pending"))
    {
      return Result.Success<PaymentConfirmation>(PaymentConfirmation.Pending);
    }

    // A transaction counts as confirmed only when it succeeded,
    // was captured (is_capture), and has not been voided or
    // refunded: Paymob can report success=true for a refunded
    // transaction, and is_auth=true without capture means the
    // funds are only held (the capture may come later).
    if (IsTrue(root, "success")
      && IsTrue(root, "is_capture")
      && !IsTrue(root, "is_void")
      && !IsTrue(root, "is_voided")
      && !IsTrue(root, "is_refund")
      && !IsTrue(root, "is_refunded"))
    {
      return Result.Success<PaymentConfirmation>(PaymentConfirmation.Confirmed);
    }

    // The outcome is unknown: the transaction is not pending, but
    // it did not capture (or is voided/refunded). Paymob's
    // Transaction Inquiry does not expose a decline signal, so
    // report Pending: Declined is final and would prevent a later
    // successful confirmation (e.g. a retry) of the same Payment.
    return Result.Success<PaymentConfirmation>(PaymentConfirmation.Pending);
  }

  /// <summary>
  /// Sends the request and parses the response body as JSON. Returns an
  /// error when the HTTP call fails or the body is not valid JSON. A
  /// transport-level failure (network error or HttpClient timeout) is
  /// also an error; cancellation of the caller's token is not (it
  /// propagates).
  /// </summary>
  private async Task<Result<JsonDocument>> SendAndParseJsonAsync(
    HttpRequestMessage request,
    CancellationToken cancellationToken,
    Func<int, string> httpErrorMessage,
    string jsonParseErrorMessage,
    string requestFailedMessage)
  {
    HttpResponseMessage response;
    try
    {
      response = await _httpClient.SendAsync(request, cancellationToken);
    }
    catch (HttpRequestException)
    {
      return Result<JsonDocument>.Error(requestFailedMessage);
    }
    // The HttpClient timeout elapsed (the caller's token was not
    // cancelled); the caller's cancellation still propagates.
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return Result<JsonDocument>.Error(requestFailedMessage);
    }

    using (response)
    {
      if (!response.IsSuccessStatusCode)
      {
        return Result<JsonDocument>.Error(httpErrorMessage((int)response.StatusCode));
      }

      var body = await response.Content.ReadAsStringAsync(cancellationToken);
      try
      {
        return Result.Success(JsonDocument.Parse(body));
      }
      catch (JsonException)
      {
        return Result<JsonDocument>.Error(jsonParseErrorMessage);
      }
    }
  }

  private async Task<string?> GetAuthTokenAsync(CancellationToken cancellationToken)
  {
    using var request = new HttpRequestMessage(HttpMethod.Post,
      new Uri(new Uri(_settings.BaseUrl), AuthTokenEndpointPath));
    request.Content = new StringContent(
      JsonSerializer.Serialize(new { api_key = _settings.ApiKey }),
      Encoding.UTF8,
      "application/json");

    var parseResult = await SendAndParseJsonAsync(
      request,
      cancellationToken,
      _ => "Paymob auth token request failed.",
      "Paymob auth token response is not valid JSON.",
      "Paymob auth token request failed.");
    if (!parseResult.IsSuccess)
    {
      return null;
    }

    using var document = parseResult.Value;
    if (document.RootElement.TryGetProperty("token", out var token)
      && token.ValueKind == JsonValueKind.String)
    {
      return token.GetString();
    }

    return null;
  }

  /// <summary>
  /// Returns whether the element has the given property with a
  /// JSON boolean value of true.
  /// </summary>
  private static bool IsTrue(JsonElement element, string propertyName)
  {
    return element.TryGetProperty(propertyName, out var property)
      && property.ValueKind == JsonValueKind.True;
  }

  /// <summary>
  /// Converts an amount to cents, rejecting amounts with more than
  /// two decimal places (they cannot be represented exactly).
  /// </summary>
  private static bool TryAmountInCents(decimal amount, out long cents)
  {
    var scaled = amount * 100m;
    if (scaled != decimal.Truncate(scaled))
    {
      cents = 0;
      return false;
    }
    cents = (long)scaled;
    return true;
  }
}
