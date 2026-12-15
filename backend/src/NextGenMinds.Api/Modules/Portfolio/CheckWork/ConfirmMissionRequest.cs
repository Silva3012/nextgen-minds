namespace NextGenMinds.Api.Modules.Portfolio.CheckWork;

public sealed record ConfirmMissionRequest(Guid AssignmentId, string? MissionKey);
