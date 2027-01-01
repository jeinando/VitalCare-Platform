using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VitalCare.Modules.Identity.Application.Accounts;

namespace VitalCare.Modules.Identity.Infrastructure.Emails;

/// <summary>The texts are in AccountEmails.resx.</summary>
internal sealed class AccountEmails(
    IEmailSender sender, IStringLocalizer<AccountEmails> texts, IOptions<EmailOptions> options) : IAccountEmails
{
    private const string VerificationPath = "/verificar-correo";

    public Task SendVerificationAsync(
        string email, EmailVerification verification, CancellationToken cancellationToken) =>
        sender.SendAsync(
            email, texts["VerificationSubject"], texts["VerificationBody", LinkFor(verification)], cancellationToken);

    public Task SendAlreadyRegisteredAsync(string email, CancellationToken cancellationToken) =>
        sender.SendAsync(
            email, texts["AlreadyRegisteredSubject"], texts["AlreadyRegisteredBody", options.Value.PortalUrl], cancellationToken);

    /// <summary>The token goes in the fragment: browsers do not send it to servers, so no log records it (ADR-011).</summary>
    private string LinkFor(EmailVerification verification) =>
        $"{options.Value.PortalUrl}{VerificationPath}#account={verification.AccountId}&token={Uri.EscapeDataString(verification.Token)}";
}
