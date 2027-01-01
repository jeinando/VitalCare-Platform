using VitalCare.Modules.Identity.Domain;

namespace VitalCare.Modules.Identity.UnitTests;

public sealed class PasswordRulesTests
{
    [Theory]
    [InlineData(PasswordRules.MinLength)]
    [InlineData(PasswordRules.MaxLength)]
    public void Accepts_the_length_limits_without_symbols_or_capitals(int length) =>
        PasswordRules.Check(Letters(length)).IsSuccess.ShouldBeTrue();

    [Fact]
    public void Rejects_fewer_characters_than_the_minimum() =>
        PasswordRules.Check(Letters(PasswordRules.MinLength - 1)).Error.ShouldBe(PasswordRules.TooShort);

    [Fact]
    public void Rejects_more_characters_than_the_maximum() =>
        PasswordRules.Check(Letters(PasswordRules.MaxLength + 1)).Error.ShouldBe(PasswordRules.TooLong);

    [Theory]
    [InlineData("qwerty123456")]
    [InlineData("QWERTY123456")]
    public void Rejects_a_common_password_in_any_case(string password) =>
        PasswordRules.Check(password).Error.ShouldBe(PasswordRules.TooCommon);

    private static string Letters(int length) => string.Concat(Enumerable.Range(0, length).Select(i => (char)('a' + (i * 7 % 26))));
}
