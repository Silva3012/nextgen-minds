namespace NextGenMinds.Api.Modules.Portfolio.Projects;

public enum PortfolioFailure
{
    /// <summary>No child is logged in.</summary>
    NoChild,

    /// <summary>No such child in the signed-in family.</summary>
    ChildNotFound,
}
