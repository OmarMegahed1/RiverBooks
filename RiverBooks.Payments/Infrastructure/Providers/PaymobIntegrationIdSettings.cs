namespace RiverBooks.Payments.Infrastructure.Providers;

using RiverBooks.Payments.Contracts;

/// <summary>
/// The Paymob integration IDs for the supported payment methods
/// (Paymob Dashboard → Developers → Payment Integrations). Each ID must
/// have the same (test/live) status as the configured secret key.
/// </summary>
public class PaymobIntegrationIdSettings
{
  /// <summary>
  /// The integration ID used for card payments.
  /// </summary>
  public long Card { get; set; }

  /// <summary>
  /// The integration ID used for Vodafone Cash payments.
  /// </summary>
  public long VodafoneCash { get; set; }

  /// <summary>
  /// The integration ID used for Fawry kiosk payments.
  /// </summary>
  public long Fawry { get; set; }

  /// <summary>
  /// Whether any integration ID is configured (used to detect a
  /// partial configuration).
  /// </summary>
  public bool HasAnyIntegrationId()
  {
    return Card > 0 || VodafoneCash > 0 || Fawry > 0;
  }

  /// <summary>
  /// Gets the name of the first missing integration ID, or null when
  /// all are configured.
  /// </summary>
  public string? FindMissing()
  {
    if (Card <= 0)
    {
      return "IntegrationIds:Card";
    }
    if (VodafoneCash <= 0)
    {
      return "IntegrationIds:VodafoneCash";
    }
    if (Fawry <= 0)
    {
      return "IntegrationIds:Fawry";
    }
    return null;
  }

  /// <summary>
  /// Gets the integration ID configured for the payment method, or 0
  /// when the method has no configured ID.
  /// </summary>
  public long IntegrationIdFor(PaymentMethod method)
  {
    return method switch
    {
      PaymentMethod.Card => Card,
      PaymentMethod.VodafoneCash => VodafoneCash,
      PaymentMethod.Fawry => Fawry,
      _ => 0
    };
  }
}
