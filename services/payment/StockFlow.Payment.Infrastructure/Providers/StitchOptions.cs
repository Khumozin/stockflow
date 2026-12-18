namespace StockFlow.Payment.Infrastructure.Providers;

/// <summary>Settings under <c>Payments:Stitch</c>. Secrets come from Vault, never from appsettings.</summary>
public class StitchOptions
{
    public const string Section = "Payments:Stitch";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Signing secret of the webhook subscription, in the form <c>whsec_...</c>.</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    public string TokenUrl { get; set; } = "https://secure.stitch.money/connect/token";
    public string ApiUrl { get; set; } = "https://api.stitch.money/graphql";

    /// <summary>Where Stitch sends the payer's browser after they approve or cancel. The result is never trusted from there.</summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>Account that receives the money. Suppliers have no bank details in this app, so one account is configured.</summary>
    public StitchBeneficiary Beneficiary { get; set; } = new();
}

public class StitchBeneficiary
{
    public string Name { get; set; } = string.Empty;
    public string BankId { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountType { get; set; } = "current";
}
