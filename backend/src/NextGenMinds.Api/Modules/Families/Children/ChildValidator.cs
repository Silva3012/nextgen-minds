namespace NextGenMinds.Api.Modules.Families.Children;

/// <summary>The add-child rules that need no database. Returns field name to messages; empty means valid.</summary>
public static class ChildValidator
{
    public const int MaxNameLength = 30;
    public const int PinLength = 4;

    public static IReadOnlyDictionary<string, string[]> Validate(AddChildRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        var name = request.DisplayName?.Trim() ?? string.Empty;
        if (name.Length is 0 or > MaxNameLength)
        {
            errors[ChildFields.DisplayName] = [$"Name must be 1 to {MaxNameLength} characters."];
        }
        else if (name.Any(IsHiddenCharacter))
        {
            errors[ChildFields.DisplayName] = ["Name can only use letters, numbers and normal punctuation."];
        }

        if (request.Avatar is null || !AvatarKeys.All.Contains(request.Avatar))
        {
            errors[ChildFields.Avatar] = ["Pick one of the avatars."];
        }

        if (request.AgeBand is null || !AgeBands.All.Contains(request.AgeBand))
        {
            errors[ChildFields.AgeBand] = ["Pick an age group."];
        }

        var pinError = ValidatePin(request.Pin);
        if (pinError is not null)
        {
            errors[ChildFields.Pin] = [pinError];
        }

        return errors;
    }

    /// <summary>True for a 4-digit PIN that is a repeat (1111) or a run of consecutive digits up or down (1234, 4321).</summary>
    public static bool IsEasyPin(string pin)
    {
        if (pin.Length != PinLength)
        {
            return false;
        }

        var step = pin[1] - pin[0];
        if (step is not (0 or 1 or -1))
        {
            return false;
        }

        for (var i = 1; i < pin.Length; i++)
        {
            if (pin[i] - pin[i - 1] != step)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsHiddenCharacter(char c) =>
        char.IsControl(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format;

    private static string? ValidatePin(string? pin)
    {
        if (pin is null || pin.Length != PinLength || !pin.All(char.IsAsciiDigit))
        {
            return $"PIN must be exactly {PinLength} digits.";
        }

        return IsEasyPin(pin)
            ? $"{ChildErrorCodes.PinTooEasy}: Pick a PIN that is harder to guess, like not 1234 or 1111."
            : null;
    }
}
