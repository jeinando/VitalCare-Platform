namespace VitalCare.Modules.Identity.Application.Accounts.VerifyEmail;

public sealed record VerifyEmailCommand(Guid AccountId, string Token, string Password);
