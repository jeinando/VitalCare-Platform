using Microsoft.AspNetCore.Identity;
using VitalCare.Modules.Identity.Application.Accounts;

namespace VitalCare.Modules.Identity.Infrastructure.Accounts;

/// <summary>Accounts on ASP.NET Core Identity (ADR-011).</summary>
internal sealed class AccountStore(UserManager<IdentityUser<Guid>> users) : IAccountStore
{
    public async Task<EmailVerification?> RegisterAsync(string email, string password)
    {
        var account = await users.FindByEmailAsync(email);
        if (account is null)
        {
            account = NewAccount(email);
            EnsureSucceeded(await users.CreateAsync(account, password));
        }
        else if (account.EmailConfirmed)
        {
            // Hashing is the slow part of registering: without it, a faster answer would reveal the account.
            users.PasswordHasher.HashPassword(account, password);
            return null;
        }
        else
        {
            await ReplacePasswordAsync(account, password);
        }

        return new EmailVerification(account.Id, await users.GenerateEmailConfirmationTokenAsync(account));
    }

    public async Task<bool> VerifyEmailAsync(Guid accountId, string token, string password)
    {
        var account = await users.FindByIdAsync(accountId.ToString());
        return account is not null
            && await users.CheckPasswordAsync(account, password)
            && (await users.ConfirmEmailAsync(account, token)).Succeeded;
    }

    /// <summary>The user name is not used to sign in, and Identity's rules for it reject some valid emails.</summary>
    private static IdentityUser<Guid> NewAccount(string email)
    {
        var id = Guid.CreateVersion7();
        return new IdentityUser<Guid> { Id = id, UserName = id.ToString(), Email = email };
    }

    /// <summary>Changes the security stamp, so the links sent before stop working.</summary>
    private async Task ReplacePasswordAsync(IdentityUser<Guid> account, string password)
    {
        account.PasswordHash = users.PasswordHasher.HashPassword(account, password);
        EnsureSucceeded(await users.UpdateSecurityStampAsync(account));
    }

    // The input was already validated, so a failure here is unexpected. Codes only: descriptions contain the email.
    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity rejected the account: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        }
    }
}
