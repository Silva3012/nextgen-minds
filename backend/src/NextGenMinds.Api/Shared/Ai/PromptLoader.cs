namespace NextGenMinds.Api.Shared.Ai;

/// <summary>
/// Reads <c>prompts/&lt;name&gt;/&lt;version&gt;.md</c> from the build output (copied from <c>backend/prompts</c>).
/// </summary>
public sealed class PromptLoader
{
    private readonly string _root;

    public PromptLoader()
        : this(Path.Combine(AppContext.BaseDirectory, "prompts"))
    {
    }

    public PromptLoader(string root) => _root = root;

    /// <summary>A missing file is a broken deployment, not an expected failure, so it throws.</summary>
    public PromptTemplate Load(string name, string version)
    {
        var path = Path.Combine(_root, name, version + ".md");
        return PromptTemplate.Parse(name, version, File.ReadAllText(path));
    }
}
