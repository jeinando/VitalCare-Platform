using VitalCare.Shared.Kernel;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Identity.Application.Accounts.RegisterAccount;

/// <summary>Succeeds whether or not the email has an account: only its owner learns it, by email (ADR-011).</summary>
public sealed class RegisterAccountHandler(IAccountStore accounts, IAccountEmails emails)
    : ICommandHandler<RegisterAccountCommand>
{
    public async Task<Result> HandleAsync(RegisterAccountCommand command, CancellationToken cancellationToken)
    {
        var validation = RegisterAccountValidator.Validate(command);
        if (validation.IsFailure)
        {
            return validation;
        }

        if (await accounts.RegisterAsync(command.Email, command.Password) is { } verification)
        {
            await emails.SendVerificationAsync(command.Email, verification, cancellationToken);
        }
        else
        {
            await emails.SendAlreadyRegisteredAsync(command.Email, cancellationToken);
        }

        return Result.Success();
    }
}
