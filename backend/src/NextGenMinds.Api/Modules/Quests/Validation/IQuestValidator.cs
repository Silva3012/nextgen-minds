using NextGenMinds.Api.Modules.Quests.Model;
using NextGenMinds.Api.Shared.Outcomes;

namespace NextGenMinds.Api.Modules.Quests.Validation;

public interface IQuestValidator
{
    /// <summary>
    /// Validates raw Quest JSON (untrusted, for example LLM output). Success carries the parsed Quest;
    /// failure carries every reason found. If the JSON does not parse, only the schema errors are returned.
    /// </summary>
    Result<Quest, IReadOnlyList<QuestValidationError>> Validate(string json);
}
