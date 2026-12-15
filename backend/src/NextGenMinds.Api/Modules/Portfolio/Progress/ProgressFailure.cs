namespace NextGenMinds.Api.Modules.Portfolio.Progress;

public enum ProgressFailure
{
    /// <summary>No child is logged in.</summary>
    NoChild,

    /// <summary>No such child in the signed-in family.</summary>
    ChildNotFound,
}
