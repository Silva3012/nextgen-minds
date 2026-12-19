namespace NextGenMinds.Api.Shared.Privacy;

/// <summary>
/// The order <see cref="IFamilyDataEraser"/>s run in. Families is last because its rows (the family, the adult and the
/// children) are the ones other tables name; the rest do not reference each other with foreign keys.
/// </summary>
public static class FamilyDataOrder
{
    public const int Insights = 10;
    public const int Portfolio = 20;
    public const int Missions = 30;
    public const int Quests = 40;
    public const int Families = 1000;
}
