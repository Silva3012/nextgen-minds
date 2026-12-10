using NextGenMinds.Api.Modules.Families.Children;

namespace NextGenMinds.UnitTests.Families;

public sealed class ChildValidatorTests
{
    private static AddChildRequest Valid(
        string name = "Sipho",
        string avatar = "create",
        string ageBand = "9-10",
        string pin = "2486") => new(name, avatar, ageBand, pin);

    [Fact]
    public void Validate_ValidRequest_HasNoErrors() =>
        Assert.True(ChildValidator.Validate(Valid()).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567890123456789012345678901")]
    public void Validate_NameEmptyOrTooLong_FailsOnDisplayName(string name) =>
        Assert.Contains(ChildFields.DisplayName, ChildValidator.Validate(Valid(name: name)).Errors.Keys);

    [Theory]
    [InlineData("Si\npho")]
    [InlineData("Si\tpho")]
    [InlineData("Si\u200Bpho")]
    public void Validate_NameWithControlOrFormatChar_FailsOnDisplayName(string name) =>
        Assert.Contains(ChildFields.DisplayName, ChildValidator.Validate(Valid(name: name)).Errors.Keys);

    [Fact]
    public void Validate_NameThirtyCharsAfterTrim_Passes() =>
        Assert.True(ChildValidator.Validate(Valid(name: "  " + new string('a', 30) + "  ")).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("dragon")]
    [InlineData("Create")]
    public void Validate_UnknownAvatar_FailsOnAvatar(string avatar) =>
        Assert.Contains(ChildFields.Avatar, ChildValidator.Validate(Valid(avatar: avatar)).Errors.Keys);

    [Theory]
    [InlineData("create")]
    [InlineData("discover")]
    [InlineData("engineer")]
    [InlineData("build")]
    [InlineData("accent")]
    [InlineData("warning")]
    public void Validate_EachKnownAvatar_Passes(string avatar) =>
        Assert.True(ChildValidator.Validate(Valid(avatar: avatar)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("8-9")]
    [InlineData("13-14")]
    public void Validate_UnknownAgeBand_FailsOnAgeBand(string ageBand) =>
        Assert.Contains(ChildFields.AgeBand, ChildValidator.Validate(Valid(ageBand: ageBand)).Errors.Keys);

    [Theory]
    [InlineData("11-12")]
    [InlineData("9-10")]
    public void Validate_KnownAgeBand_Passes(string ageBand) =>
        Assert.True(ChildValidator.Validate(Valid(ageBand: ageBand)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("24861")]
    [InlineData("24a6")]
    [InlineData("24 6")]
    [InlineData("٢٤٨٦")]
    public void Validate_PinNotFourAsciiDigits_FailsOnPinWithoutEasyCode(string pin)
    {
        var validation = ChildValidator.Validate(Valid(pin: pin));

        Assert.Contains(ChildFields.Pin, validation.Errors.Keys);
        Assert.DoesNotContain(ChildFields.Pin, validation.Codes.Keys);
    }

    [Fact]
    public void Validate_NullFields_ReturnsErrorsInsteadOfThrowing()
    {
        var validation = ChildValidator.Validate(new AddChildRequest(null!, null!, null!, null!));

        Assert.Equal(4, validation.Errors.Count);
    }

    public static TheoryData<string> EasyPins()
    {
        var pins = new TheoryData<string>();
        for (var digit = 0; digit <= 9; digit++)
        {
            pins.Add(new string((char)('0' + digit), 4));
        }

        for (var start = 0; start <= 6; start++)
        {
            pins.Add(string.Concat(Enumerable.Range(start, 4)));
        }

        for (var start = 9; start >= 3; start--)
        {
            pins.Add(string.Concat(Enumerable.Range(0, 4).Select(i => start - i)));
        }

        return pins;
    }

    [Theory]
    [MemberData(nameof(EasyPins))]
    public void Validate_EasyPin_FailsWithPinTooEasyCode(string pin)
    {
        var validation = ChildValidator.Validate(Valid(pin: pin));

        Assert.Equal(ChildErrorCodes.PinTooEasy, validation.Codes[ChildFields.Pin]);
        Assert.DoesNotContain(ChildErrorCodes.PinTooEasy, validation.Errors[ChildFields.Pin][0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1235")]
    [InlineData("7890")]
    [InlineData("1357")]
    [InlineData("1122")]
    [InlineData("2486")]
    [InlineData("0121")]
    public void Validate_HardEnoughPin_Passes(string pin) =>
        Assert.True(ChildValidator.Validate(Valid(pin: pin)).IsValid);
}
