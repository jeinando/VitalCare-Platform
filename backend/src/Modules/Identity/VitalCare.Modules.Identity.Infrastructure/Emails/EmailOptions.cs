namespace VitalCare.Modules.Identity.Infrastructure.Emails;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>The Azure Communication Services endpoint. Empty only in development.</summary>
    public string Endpoint { get; init; } = string.Empty;

    public string Sender { get; init; } = string.Empty;

    /// <summary>Origin of the portal, which the links open.</summary>
    public string PortalUrl { get; init; } = string.Empty;
}
