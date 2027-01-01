using Azure;
using Azure.Communication.Email;
using Azure.Identity;
using Microsoft.Extensions.Options;

namespace VitalCare.Modules.Identity.Infrastructure.Emails;

/// <summary>Azure Communication Services, called with the API's managed identity (ADR-007, ADR-011).</summary>
internal sealed class AzureEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    private readonly EmailClient _client =
        new(new Uri(options.Value.Endpoint), new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned));

    /// <summary>Returns when Azure accepts the message, without waiting for the delivery.</summary>
    public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken) =>
        _client.SendAsync(
            WaitUntil.Started,
            new EmailMessage(options.Value.Sender, recipient, new EmailContent(subject) { PlainText = body }),
            cancellationToken);
}
