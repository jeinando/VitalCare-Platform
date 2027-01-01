namespace VitalCare.Modules.Identity.Application.Accounts;

public interface IAccountEmails
{
    Task SendVerificationAsync(string email, EmailVerification verification, CancellationToken cancellationToken);

    Task SendAlreadyRegisteredAsync(string email, CancellationToken cancellationToken);
}
