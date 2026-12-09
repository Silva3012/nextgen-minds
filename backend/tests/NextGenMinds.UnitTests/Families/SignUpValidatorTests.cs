using NextGenMinds.Api.Modules.Families.Auth;

namespace NextGenMinds.UnitTests.Families;

public sealed class SignUpValidatorTests
{
    private static SignUpRequest Valid() => new("Thandi", "thandi@example.com", "correct horse battery", true);

    [Fact]
    public void Validate_ValidRequest_HasNoErrors()
    {
        var errors = SignUpValidator.Validate(Valid());

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_NoConsent_ReportsConsentField()
    {
        var errors = SignUpValidator.Validate(Valid() with { Consent = false });

        Assert.Equal([SignUpFields.Consent], errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankName_ReportsNameField(string name)
    {
        var errors = SignUpValidator.Validate(Valid() with { Name = name });

        Assert.Equal([SignUpFields.Name], errors.Keys);
    }

    [Fact]
    public void Validate_NameOver80Characters_ReportsNameField()
    {
        var errors = SignUpValidator.Validate(Valid() with { Name = new string('a', 81) });

        Assert.Equal([SignUpFields.Name], errors.Keys);
    }

    [Fact]
    public void Validate_NameOf80Characters_IsAccepted()
    {
        var errors = SignUpValidator.Validate(Valid() with { Name = new string('a', 80) });

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("a@b")]
    [InlineData("Thandi <thandi@example.com>")]
    public void Validate_BadEmail_ReportsEmailField(string email)
    {
        var errors = SignUpValidator.Validate(Valid() with { Email = email });

        Assert.Equal([SignUpFields.Email], errors.Keys);
    }

    [Fact]
    public void Validate_NineCharacterPassword_ReportsPasswordField()
    {
        var errors = SignUpValidator.Validate(Valid() with { Password = new string('x', 9) });

        Assert.Equal([SignUpFields.Password], errors.Keys);
    }

    [Fact]
    public void Validate_TenCharacterPasswordWithoutSymbols_IsAccepted()
    {
        var errors = SignUpValidator.Validate(Valid() with { Password = new string('x', 10) });

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_EverythingWrong_ReportsAllFields()
    {
        var errors = SignUpValidator.Validate(new SignUpRequest(string.Empty, string.Empty, string.Empty, false));

        Assert.Equal(4, errors.Count);
    }
}
