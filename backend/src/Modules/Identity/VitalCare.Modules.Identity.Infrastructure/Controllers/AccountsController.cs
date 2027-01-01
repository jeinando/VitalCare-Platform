using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VitalCare.Modules.Identity.Application.Accounts.RegisterAccount;
using VitalCare.Modules.Identity.Application.Accounts.VerifyEmail;
using VitalCare.Shared.Infrastructure.Http;
using VitalCare.Shared.Kernel.Messaging;

namespace VitalCare.Modules.Identity.Infrastructure.Controllers;

[ApiController]
[Route("identity/accounts")]
[EnableRateLimiting(AccountRateLimit.PolicyName)]
public sealed class AccountsController(
    ICommandHandler<RegisterAccountCommand> registerAccount,
    ICommandHandler<VerifyEmailCommand> verifyEmail) : ControllerBase
{
    /// <summary>The answer is the same whether or not the email already has an account.</summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult> Register(RegisterAccountRequest request, CancellationToken cancellationToken)
    {
        var result = await registerAccount.HandleAsync(
            new RegisterAccountCommand(request.Email.Trim(), request.Password), cancellationToken);
        return result.IsSuccess ? Accepted() : result.Error.ToProblem();
    }

    [HttpPost("verification")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var result = await verifyEmail.HandleAsync(
            new VerifyEmailCommand(request.AccountId, request.Token, request.Password), cancellationToken);
        return result.IsSuccess ? NoContent() : result.Error.ToProblem();
    }
}

public sealed record RegisterAccountRequest(string Email, string Password);

public sealed record VerifyEmailRequest(Guid AccountId, string Token, string Password);
