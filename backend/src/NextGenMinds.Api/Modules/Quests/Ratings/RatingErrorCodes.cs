namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>Values of <c>code</c> (404, 409) and of <c>fieldCodes</c> (400) for ratings. A client may recognise these; it never parses the messages.</summary>
public static class RatingErrorCodes
{
    public const string QuestNotFound = "quest_not_found";
    public const string ProjectNotFinished = "project_not_finished";
    public const string StarsOutOfRange = "stars_out_of_range";
    public const string CommentTooLong = "comment_too_long";
    public const string CommentNotAllowed = "comment_not_allowed";
    public const string CommentContactDetails = "comment_contact_details";
}
