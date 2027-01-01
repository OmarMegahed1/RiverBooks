namespace RiverBooks.Payments.Contracts;

/// <summary>
/// The outcome of asking the external payment provider whether a Payment is confirmed.
/// </summary>
public enum PaymentConfirmation
{
  /// <summary>The provider confirmed the Payment.</summary>
  Confirmed,

  /// <summary>The provider declined the Payment.</summary>
  Declined,

  /// <summary>The provider has not decided yet.</summary>
  Pending
}
