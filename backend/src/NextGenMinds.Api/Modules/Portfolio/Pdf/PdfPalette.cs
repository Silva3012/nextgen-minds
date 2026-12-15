using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>The design-token colours used as accents on a white page (printing the dark app background would waste ink).</summary>
internal static class PdfPalette
{
    public const string Ink = "#1C1B12";
    public const string Muted = "#5E5B44";
    public const string Line = "#D9D6BE";
    public const string Accent = "#EDEA3A";

    public static string For(Pillar pillar) => pillar switch
    {
        Pillar.Create => "#F28B6B",
        Pillar.Discover => "#5CC8C2",
        Pillar.Engineer => "#7DA9F5",
        Pillar.Build => "#7BD88F",
        _ => "#EDEA3A", // Show uses the accent, as in the app
    };
}
