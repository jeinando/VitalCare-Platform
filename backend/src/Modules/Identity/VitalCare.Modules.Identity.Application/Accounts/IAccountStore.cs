namespace VitalCare.Modules.Identity.Application.Accounts;

/// <summary>The accounts and their credentials.</summary>
public interface IAccountStore
{
    /// <summary>
    /// Creates an unverified account, or sets the password of one that was never verified. Returns null when
    /// the email already has a verified account, after the same password hashing work.
    /// </summary>
    Task<EmailVerification?> RegisterAsync(string email, string password);

    /// <summary>False when the account, the token or the password is not valid.</summary>
    Task<bool> VerifyEmailAsync(Guid accountId, string token, string password);
}

public sealed record EmailVerification(Guid AccountId, string Token);
