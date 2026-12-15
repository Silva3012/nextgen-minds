using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>
/// The rules for a rating that need no database. The comment may feed the eval set later, so it gets the blocked-term screen
/// and may hold no email address or link. Digits are fine: adults write "took 3 sessions". Messages are written for an adult.
/// </summary>
public sealed class RatingValidator(BlockedTermScreen blockedTerms)
{
    public RatingValidation Validate(SaveRatingRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var codes = new Dictionary<string, string>();

        if (request.Stars is < RatingRules.MinStars or > RatingRules.MaxStars)
        {
            Fail(RatingFields.Stars, $"Choose {RatingRules.MinStars} to {RatingRules.MaxStars} stars.", RatingErrorCodes.StarsOutOfRange);
        }

        var comment = request.Comment?.Trim() ?? string.Empty;
        if (comment.Length > RatingRules.MaxCommentLength)
        {
            Fail(
                RatingFields.Comment,
                $"Keep your comment to {RatingRules.MaxCommentLength} letters or less.",
                RatingErrorCodes.CommentTooLong);
        }
        else if (ContactDetails.ContainsEmailOrLink(comment))
        {
            Fail(RatingFields.Comment, "Please leave out email addresses and links.", RatingErrorCodes.CommentContactDetails);
        }
        else if (comment.Length > 0 && !blockedTerms.IsAllowed(comment))
        {
            Fail(RatingFields.Comment, "Please reword your comment. It mentions something we don't allow.", RatingErrorCodes.CommentNotAllowed);
        }

        return new RatingValidation(errors, codes);

        void Fail(string field, string message, string code)
        {
            errors[field] = [message];
            codes[field] = code;
        }
    }
}
