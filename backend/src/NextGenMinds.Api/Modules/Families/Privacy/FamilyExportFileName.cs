using System.Globalization;

namespace NextGenMinds.Api.Modules.Families.Privacy;

/// <summary>The download name: <c>nextgen-minds-family-&lt;yyyy-MM-dd&gt;.zip</c>.</summary>
public static class FamilyExportFileName
{
    public static string For(DateOnly madeOn) =>
        $"nextgen-minds-family-{madeOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.zip";
}
