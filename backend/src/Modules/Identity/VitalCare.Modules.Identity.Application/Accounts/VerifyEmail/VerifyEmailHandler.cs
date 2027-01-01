using VitalCare.Shared.Kernel;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Identity.Application.Accounts.VerifyEmail;

/// <summary>
/// Asks for the password too: whoever opens the link must also be who registered. Otherwise a stranger could
/// register someone else's email and wait for its owner to open the link (ADR-011).
/// </summary>
public sealed class VerifyEmailHandler(IAccountStore accounts) : ICommandHandler<VerifyEmailCommand>
{
    public static readonly Error NotVerified =
        Error.Validation("email.not_verified", "The account, the token or the password is not valid.");

    public async Task<Result> HandleAsync(VerifyEmailCommand command, CancellationToken cancellationToken) =>
        await accounts.VerifyEmailAsync(command.AccountId, command.Token, command.Password)
            ? Result.Success()
            : Result.Failure(NotVerified);
}
