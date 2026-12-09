using NextGenMinds.Api.Shared.Ai;

namespace NextGenMinds.UnitTests.Ai;

public sealed class PromptTemplateTests
{
    private const string Text = "# Title, ignored\n\n<!-- system -->\nHello {{name}}.\nLine two.\n\n<!-- request -->\nAsk {{ topic }}\n";

    private static readonly IReadOnlyDictionary<string, string> _values =
        new Dictionary<string, string> { ["name"] = "Sam", ["topic"] = "science" };

    [Fact]
    public void Render_KnownSection_FillsPlaceholdersAndIgnoresTheTitle()
    {
        var template = PromptTemplate.Parse("demo", "v1", Text);

        Assert.Equal("Hello Sam.\nLine two.", template.Render("system", _values));
        Assert.Equal("Ask science", template.Render("request", _values));
    }

    [Fact]
    public void Render_MissingValue_Throws()
    {
        var template = PromptTemplate.Parse("demo", "v1", Text);

        var error = Assert.Throws<InvalidOperationException>(() => template.Render("system", new Dictionary<string, string>()));

        Assert.Contains("name", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_UnknownSection_Throws()
    {
        var template = PromptTemplate.Parse("demo", "v1", Text);

        Assert.Throws<InvalidOperationException>(() => template.Render("retry", _values));
    }

    [Fact]
    public void Render_ValueContainingAPlaceholder_IsNotExpandedAgain()
    {
        var template = PromptTemplate.Parse("demo", "v1", Text);
        var values = new Dictionary<string, string> { ["name"] = "{{topic}}", ["topic"] = "x" };

        Assert.Equal("Hello {{topic}}.\nLine two.", template.Render("system", values));
    }

    [Fact]
    public void Parse_WindowsLineEndings_StillFindsSections()
    {
        var template = PromptTemplate.Parse("demo", "v1", Text.Replace("\n", "\r\n", StringComparison.Ordinal));

        Assert.Equal("Ask science", template.Render("request", _values));
    }

    [Fact]
    public void Load_ShippedPrompts_AreInTheBuildOutputWithTheirVersion()
    {
        var loader = new PromptLoader();

        var generator = loader.Load("quest-generator", "v1");
        var review = loader.Load("safety-review", "v1");

        Assert.Equal("v1", generator.Version);
        Assert.Equal("v1", review.Version);
    }
}
