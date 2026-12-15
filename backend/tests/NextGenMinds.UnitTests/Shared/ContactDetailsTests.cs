using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.UnitTests.Shared;

public sealed class ContactDetailsTests
{
    [Theory]
    [InlineData("a@b")]
    [InlineData("http://x")]
    [InlineData("https://example.com")]
    [InlineData("www.thing.net")]
    [InlineData("shop.com")]
    public void ContainsEmailOrLink_EmailOrLink_ReturnsTrue(string text) =>
        Assert.True(ContactDetails.ContainsEmailOrLink(text));

    [Theory]
    [InlineData("")]
    [InlineData("We made juice and it took 3 sessions.")]
    [InlineData("Version 2.5 of the plan")]
    public void ContainsEmailOrLink_PlainText_ReturnsFalse(string text) =>
        Assert.False(ContactDetails.ContainsEmailOrLink(text));
}
