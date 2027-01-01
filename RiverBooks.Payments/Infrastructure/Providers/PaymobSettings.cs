namespace RiverBooks.Payments.Infrastructure.Providers;

/// <summary>
/// Settings for the Paymob HTTP provider, bound from the "Paymob"
/// configuration section.
/// </summary>
public class PaymobSettings
{
  public const string SectionName = "Paymob";

  /// <summary>
  /// The Paymob base URL, e.g. https://accept.paymob.com.
  /// Required: the startup validation rejects a missing BaseUrl.
  /// </summary>
  public string BaseUrl { get; set; } = string.Empty;

  /// <summary>
  /// The Paymob secret key, used to authorize Intention API calls.
  /// </summary>
  public string SecretKey { get; set; } = string.Empty;

  /// <summary>
  /// The Paymob API key, used to obtain a bearer token for
  /// Transaction Inquiry calls.
  /// </summary>
  public string ApiKey { get; set; } = string.Empty;

  /// <summary>
  /// The Paymob integration ID for each supported payment method.
  /// </summary>
  public PaymobIntegrationIdSettings IntegrationIds { get; set; } = new();
}
