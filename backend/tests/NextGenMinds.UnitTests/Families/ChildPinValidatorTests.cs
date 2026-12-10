using NextGenMinds.Api.Modules.Families.Children;

namespace NextGenMinds.UnitTests.Families;

public sealed class ChildPinValidatorTests
{
    [Fact]
    public void Validate_GoodPin_IsValid() =>
        Assert.True(ChildValidator.Validate(new SetChildPinRequest("2486")).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("24861")]
    [InlineData("24a6")]
    [InlineData("２４８６")]
    public void Validate_MalformedPin_FailsOnPinWithoutCode(string pin)
    {
        var result = ChildValidator.Validate(new SetChildPinRequest(pin));

        Assert.Contains(ChildFields.Pin, result.Errors.Keys);
        Assert.Empty(result.Codes);
    }

    [Theory]
    [InlineData("1111")]
    [InlineData("1234")]
    [InlineData("4321")]
    public void Validate_EasyPin_FailsWithPinTooEasyCode(string pin)
    {
        var result = ChildValidator.Validate(new SetChildPinRequest(pin));

        Assert.False(result.IsValid);
        Assert.Equal(ChildErrorCodes.PinTooEasy, result.Codes[ChildFields.Pin]);
    }

    [Fact]
    public void Validate_NullPin_Fails() =>
        Assert.False(ChildValidator.Validate(new SetChildPinRequest(null!)).IsValid);
}
