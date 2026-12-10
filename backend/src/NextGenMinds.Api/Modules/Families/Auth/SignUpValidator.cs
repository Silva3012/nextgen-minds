using System.Net.Mail;

namespace NextGenMinds.Api.Modules.Families.Auth;

/// <summary>The sign-up rules that need no database. Returns field name to messages; empty means valid.</summary>
public static class SignUpValidator
{
    public const int MaxNameLength = 80;
    public const int MaxEmailLength = 256;

    public static IReadOnlyDictionary<string, string[]> Validate(SignUpRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > MaxNameLength)
        {
            errors[SignUpFields.Name] = [$"Name must be 1 to {MaxNameLength} characters."];
        }

        if (!IsValidEmail(request.Email))
        {
            errors[SignUpFields.Email] = ["Enter a valid email address."];
        }

        var password = request.Password ?? string.Empty;
        if (password.Length < PasswordPolicy.MinLength)
        {
            errors[SignUpFields.Password] = [$"Password must be at least {PasswordPolicy.MinLength} characters."];
        }
        else if (password.Length > PasswordPolicy.MaxLength)
        {
            errors[SignUpFields.Password] = [$"Password must be at most {PasswordPolicy.MaxLength} characters."];
        }

        if (!request.Consent)
        {
            errors[SignUpFields.Consent] = ["You need to agree before we can create the account."];
        }

        return errors;
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > MaxEmailLength)
        {
            return false;
        }

        return MailAddress.TryCreate(email.Trim(), out var parsed)
            && string.Equals(parsed.Address, email.Trim(), StringComparison.Ordinal)
            && parsed.Host.Contains('.', StringComparison.Ordinal);
    }
}
