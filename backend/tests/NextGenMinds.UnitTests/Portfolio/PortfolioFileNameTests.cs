using NextGenMinds.Api.Modules.Portfolio.Pdf;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class PortfolioFileNameTests
{
    private static readonly DateOnly _day = new(2026, 12, 5);

    [Theory]
    [InlineData("Sipho", "portfolio-sipho-2026-12-05.pdf")]
    [InlineData("Mary Jane", "portfolio-mary-jane-2026-12-05.pdf")]
    [InlineData("Zoë", "portfolio-zoe-2026-12-05.pdf")]
    [InlineData("  O'Neil!! ", "portfolio-o-neil-2026-12-05.pdf")]
    [InlineData("\"x\r\nSet-Cookie: a", "portfolio-x-set-cookie-a-2026-12-05.pdf")]
    [InlineData("🙂", "portfolio-child-2026-12-05.pdf")]
    public void For_DisplayName_GivesASafeLowerCaseSlug(string name, string expected) =>
        Assert.Equal(expected, PortfolioFileName.For(name, _day));
}
