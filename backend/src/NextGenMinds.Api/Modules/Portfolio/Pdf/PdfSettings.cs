using QuestPDF.Infrastructure;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>QuestPDF's process-wide settings. Applied once at startup; applying again is harmless.</summary>
public static class PdfSettings
{
    public static void Apply()
    {
        // Community licence (free under US$1M annual revenue; approved by the product owner).
        QuestPDF.Settings.License = LicenseType.Community;

        // Children type their own text, and the bundled Lato has no emoji: draw an empty box instead of failing the whole PDF.
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }
}
