using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Privacy;

public sealed record ExportedConfirmation(Guid AssignmentId, string MissionKey, Pillar Pillar, DateTimeOffset ConfirmedAt);
