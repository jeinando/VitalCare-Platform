namespace VitalCare.Modules.Identity.Infrastructure.Emails;

public interface IEmailSender
{
    Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken);
}
