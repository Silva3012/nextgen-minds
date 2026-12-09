using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Evals;

/// <summary>The Quest the safety review looked at. <paramref name="Quest"/> is null when the JSON could not be parsed back.</summary>
internal sealed record BlockedDraft(string Json, Quest? Quest);
