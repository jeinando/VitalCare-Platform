using System.Net.Mail;
using VitalCare.Modules.Identity.Domain;
using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Identity.Application.Accounts.RegisterAccount;

public static class RegisterAccountValidator
{
    /// <summary>The longest address that email can deliver to (RFC 5321).</summary>
    public const int EmailMaxLength = 254;

    public static readonly Error InvalidEmail = Error.Validation("email.invalid", "The email address is not valid.");

    public static Result Validate(RegisterAccountCommand command) =>
        IsEmail(command.Email) ? PasswordRules.Check(command.Password) : Result.Failure(InvalidEmail);

    // The comparison rejects what MailAddress also accepts, such as "Name <name@example.com>".
    private static bool IsEmail(string email) =>
        email.Length <= EmailMaxLength && MailAddress.TryCreate(email, out var address) && address.Address == email;
}
