using NextGenMinds.Api.Modules.Families.Privacy;

namespace NextGenMinds.UnitTests.Families.Privacy;

public sealed class DeleteFamilyFieldsTests
{
    [Theory]
    [InlineData("DELETE", true)]
    [InlineData("  DELETE  ", true)]
    [InlineData("delete", false)]
    [InlineData("Delete", false)]
    [InlineData("DELET", false)]
    [InlineData("DELETE ME", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsConfirmed_Word_MatchesOnlyTheExactWord(string? typed, bool expected)
    {
        Assert.Equal(expected, DeleteFamilyFields.IsConfirmed(typed));
    }

    [Fact]
    public void FieldCodes_AreTheOnesInTheContract()
    {
        Assert.Equal("password_incorrect", DeleteFamilyFields.PasswordIncorrect);
        Assert.Equal("confirmation_mismatch", DeleteFamilyFields.ConfirmationMismatch);
    }

    [Fact]
    public void ExportFileName_ForADate_IsTheDocumentedName()
    {
        Assert.Equal("nextgen-minds-family-2026-12-18.zip", FamilyExportFileName.For(new DateOnly(2026, 12, 18)));
    }
}
