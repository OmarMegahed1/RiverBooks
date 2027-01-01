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
        amount = AmountInCents(details.Amount),
        currency = details.Currency.ToString(),
        payment_methods = new[] { integrationId },
        special_reference = details.PaymentId.ToString()
      }), Encoding.UTF8, "application/json");

    using var response = await _httpClient.SendAsync(request, cancellationToken);
    if (!response.IsSuccessStatusCode)
    {
      return Result<Guid>.Error(
        $"Paymob rejected the payment ({(int)response.StatusCode}).");
    }

    var body = await response.Content.ReadAsStringAsync(cancellationToken);
    JsonDocument document;
    try
    {
      document = JsonDocument.Parse(body);
    }
    catch (JsonException)
    {
      return Result<Guid>.Error("Paymob intention response is invalid.");
    }

    using (document)
    {
      if (!document.RootElement.TryGetProperty("id", out _))
      {
        return Result<Guid>.Error("Paymob intention response is invalid.");
      }
    }

    // The created Payment is identified by its local id; the Paymob
    // intention id is not part of v1's contract.
    return Result.Success(details.PaymentId);
  }

  public async Task<Result<PaymentConfirmation>> ConfirmPaymentAsync(CreatePaymentDetails details,
    CancellationToken cancellationToken = default)
  {
    // The Transaction Inquiry is authenticated with a bearer token
    // obtained from the API key.
    string? authToken;
    try
    {
      authToken = await GetAuthTokenAsync(cancellationToken);
    }
    catch (Exception)
    {
      return Result<PaymentConfirmation>.Error(
        "Could not obtain a Paymob auth token.");
    }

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

    using var response = await _httpClient.SendAsync(request, cancellationToken);
    if (!response.IsSuccessStatusCode)
    {
      return Result<PaymentConfirmation>.Error(
        $"Paymob rejected the transaction inquiry ({(int)response.StatusCode}).");
    }

    var transactionBody = await response.Content.ReadAsStringAsync(cancellationToken);
    JsonDocument document;
    try
    {
      document = JsonDocument.Parse(transactionBody);
    }
    catch (JsonException)
    {
      return Result<PaymentConfirmation>.Error(
        "Paymob transaction inquiry response is not valid JSON.");
    }

    using (document)
    {
      var root = document.RootElement;

      // The transaction must match the Payment being confirmed: the
      // amount and currency are required, and must be equal.
      if (!root.TryGetProperty("amount_cents", out var amountElement)
        || amountElement.ValueKind != JsonValueKind.Number
        || !amountElement.TryGetInt64(out var amountCents)
        || amountCents != AmountInCents(details.Amount))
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

      if (root.TryGetProperty("pending", out var pendingElement)
        && pendingElement.ValueKind == JsonValueKind.True)
      {
        return Result.Success<PaymentConfirmation>(PaymentConfirmation.Pending);
      }

      if (root.TryGetProperty("success", out var successElement)
        && successElement.ValueKind == JsonValueKind.True)
      {
        return Result.Success<PaymentConfirmation>(PaymentConfirmation.Confirmed);
      }

      return Result.Success<PaymentConfirmation>(PaymentConfirmation.Declined);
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

    using var response = await _httpClient.SendAsync(request, cancellationToken);
    if (!response.IsSuccessStatusCode)
    {
      return null;
    }

    var body = await response.Content.ReadAsStringAsync(cancellationToken);
    using var document = JsonDocument.Parse(body);
    if (document.RootElement.TryGetProperty("token", out var token)
      && token.ValueKind == JsonValueKind.String)
    {
      return token.GetString();
    }

    return null;
  }

  private static long AmountInCents(decimal amount)
  {
    return (long)(amount * 100);
  }
}
