using NSubstitute;
using VitalCare.Modules.Identity.Application.Accounts;
using VitalCare.Modules.Identity.Application.Accounts.RegisterAccount;
using VitalCare.Modules.Identity.Domain;

namespace VitalCare.Modules.Identity.UnitTests;

public sealed class RegisterAccountHandlerTests
{
    private const string Email = "ana@example.com";
    private const string Password = "una frase larga";

    private readonly IAccountStore _accounts = Substitute.For<IAccountStore>();
    private readonly IAccountEmails _emails = Substitute.For<IAccountEmails>();

    [Fact]
    public async Task A_new_email_receives_the_verification()
    {
        var verification = new EmailVerification(Guid.NewGuid(), "token");
        _accounts.RegisterAsync(Email, Password).Returns(verification);

        var result = await RegisterAsync(Email, Password);

        result.IsSuccess.ShouldBeTrue();
        await _emails.Received(1).SendVerificationAsync(Email, verification, CancellationToken.None);
    }

    [Fact]
    public async Task A_registered_email_gets_the_same_result_and_a_notice()
    {
        _accounts.RegisterAsync(Email, Password).Returns((EmailVerification?)null);

        var result = await RegisterAsync(Email, Password);

        result.IsSuccess.ShouldBeTrue();
        await _emails.Received(1).SendAlreadyRegisteredAsync(Email, CancellationToken.None);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("ana@")]
    [InlineData("Ana <ana@example.com>")]
    public async Task An_invalid_email_is_rejected(string email)
    {
        var result = await RegisterAsync(email, Password);

        result.Error.ShouldBe(RegisterAccountValidator.InvalidEmail);
        _accounts.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_password_that_breaks_the_rules_is_rejected()
    {
        var result = await RegisterAsync(Email, "corta");

        result.Error.ShouldBe(PasswordRules.TooShort);
        _accounts.ReceivedCalls().ShouldBeEmpty();
    }

    private Task<VitalCare.Shared.Kernel.Result> RegisterAsync(string email, string password) =>
        new RegisterAccountHandler(_accounts, _emails)
            .HandleAsync(new RegisterAccountCommand(email, password), CancellationToken.None);
}
