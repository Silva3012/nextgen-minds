namespace NextGenMinds.Evals;

/// <summary>
/// One family's rating of a Quest, as exported for the eval set. It deliberately has no family, adult or child id and no child name:
/// the parent's stars and words, the Quest they are about, and the day.
/// </summary>
/// <param name="QuestId">The library (original) Quest the rating counts toward.</param>
/// <param name="QuestTitle">Its title, or null when the Quest no longer exists (its family was deleted).</param>
/// <param name="Stars">1 to 5.</param>
/// <param name="Comment">The parent's words, or null.</param>
/// <param name="RatedOn">The day it was last saved. No time of day, so a rating is harder to tie to one family.</param>
internal sealed record PilotRating(Guid QuestId, string? QuestTitle, int Stars, string? Comment, DateOnly RatedOn);
