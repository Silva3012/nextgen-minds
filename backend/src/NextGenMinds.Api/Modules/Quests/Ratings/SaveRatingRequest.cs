namespace NextGenMinds.Api.Modules.Quests.Ratings;

/// <summary>Body of <c>PUT /quests/{questId}/rating</c>.</summary>
/// <param name="Stars">1 to 5. A missing value reads as 0 and is refused.</param>
/// <param name="Comment">Optional, up to 280 letters. No email address or link.</param>
public sealed record SaveRatingRequest(int Stars, string? Comment);
