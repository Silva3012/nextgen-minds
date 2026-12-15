namespace NextGenMinds.Api.Modules.Quests.Validation;

/// <summary>The shape of a mission key in schema v2: short, lower-case letters and digits ("m1", "m2"). One definition for the schema and the rule.</summary>
public static class MissionKeyFormat
{
    public const int MaxLength = 20;

    public const string Pattern = "^[a-z][a-z0-9]{0,19}$";
}
