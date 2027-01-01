using VitalCare.Shared.Kernel;

namespace VitalCare.Modules.Identity.Domain;

/// <summary>What a password must meet (ADR-011): length, and not being a common one. No symbol or capital letter rules.</summary>
public static class PasswordRules
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public static readonly Error TooShort =
        Error.Validation("password.too_short", $"The password has fewer than {MinLength} characters.");

    public static readonly Error TooLong =
        Error.Validation("password.too_long", $"The password has more than {MaxLength} characters.");

    public static readonly Error TooCommon =
        Error.Validation("password.too_common", "The password is in the list of common passwords.");

    private const string CommonPasswordsResource = "VitalCare.Modules.Identity.Domain.common-passwords.txt";

    private static readonly Lazy<HashSet<string>> CommonPasswords = new(ReadCommonPasswords);

    public static Result Check(string password) => password switch
    {
        { Length: < MinLength } => Result.Failure(TooShort),
        { Length: > MaxLength } => Result.Failure(TooLong),
        _ when CommonPasswords.Value.Contains(password) => Result.Failure(TooCommon),
        _ => Result.Success(),
    };

    private static HashSet<string> ReadCommonPasswords()
    {
        using var stream = typeof(PasswordRules).Assembly.GetManifestResourceStream(CommonPasswordsResource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n').ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
