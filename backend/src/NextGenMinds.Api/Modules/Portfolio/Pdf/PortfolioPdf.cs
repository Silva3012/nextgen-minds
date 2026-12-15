using System.Globalization;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Quests.Model;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>
/// The portfolio as an A4 document: a cover page (name, date, four levels, badges), then one section per project starting
/// on its own page. All text, including what the child wrote, is drawn as plain text. Uses QuestPDF's bundled Lato.
/// </summary>
public sealed class PortfolioPdf(PortfolioPdfModel model) : IDocument
{
    private const int _photoDpi = 110;
    private const float _photoHeight = 110;

    // Room for a mission's heading plus its photo row: a heading never sits alone at the bottom of a page.
    private const float _missionKeepTogether = _photoHeight + 40;

    public DocumentMetadata GetMetadata() => new() { Title = $"{model.ChildName}'s portfolio" };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(t => t.FontSize(11).FontColor(PdfPalette.Ink));
            page.Content().Column(column =>
            {
                column.Spacing(14);
                column.Item().Element(Cover);
                foreach (var project in model.Projects)
                {
                    column.Item().PageBreak();
                    column.Item().Element(c => Project(c, project));
                }

                if (model.OlderProjectsTrimmed)
                {
                    column.Item().Text(PortfolioPdfLimits.OlderProjectsNote).Italic().FontColor(PdfPalette.Muted);
                }

                if (model.PhotosTrimmed)
                {
                    column.Item().Text(PortfolioPdfLimits.PhotosNote).Italic().FontColor(PdfPalette.Muted);
                }
            });
            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(9).FontColor(PdfPalette.Muted));
                t.Span("Page ");
                t.CurrentPageNumber();
                t.Span(" of ");
                t.TotalPages();
            });
        });
    }

    private void Cover(IContainer container) =>
        container.Column(column =>
        {
            column.Spacing(10);
            column.Item().Text($"{model.ChildName}'s portfolio").FontSize(26).Bold();
            column.Item().Text($"Made on {model.MadeOn.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}").FontColor(PdfPalette.Muted);
            column.Item().PaddingTop(10).Text("My four pillars").FontSize(16).Bold();
            foreach (var pillar in model.Pillars)
            {
                column.Item().Row(row =>
                {
                    row.ConstantItem(90).Element(c => PillarChip(c, pillar.Pillar));
                    row.RelativeItem().PaddingLeft(10).AlignMiddle().Text(PillarText(pillar));
                });
            }

            column.Item().PaddingTop(10).Text("Badges").FontSize(16).Bold();
            if (model.Badges.Count == 0)
            {
                column.Item().Text("No badges yet.").FontColor(PdfPalette.Muted);
            }

            foreach (var badge in model.Badges)
            {
                column.Item().Text(BadgeText(badge));
            }
        });

    private static string PillarText(PillarProgress pillar)
    {
        var missions = pillar.ConfirmedCount == 1 ? "1 mission checked" : $"{pillar.ConfirmedCount} missions checked";
        return $"{pillar.Level} · {missions}";
    }

    private static string BadgeText(BadgeView badge) =>
        badge.QuestTitle is { Length: > 0 } quest ? $"{badge.Title} · {quest}" : badge.Title;

    private static void Project(IContainer container, PdfProject project) =>
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Text(project.Title).FontSize(20).Bold();
            column.Item().Row(row =>
            {
                row.AutoItem().Text(StatusLine(project)).FontColor(PdfPalette.Muted);
                if (project.HasStamp)
                {
                    row.AutoItem().PaddingLeft(10).Background(PdfPalette.Accent).PaddingHorizontal(8).PaddingVertical(1).Text("Quest stamp").Bold();
                }
            });
            foreach (var mission in project.Missions)
            {
                column.Item().EnsureSpace(_missionKeepTogether).Element(c => Mission(c, mission));
            }
        });

    private static string StatusLine(PdfProject project) =>
        project.Finished ? "Finished" : $"In progress · {project.MissionsDone} of {project.MissionsTotal} missions";

    private static void Mission(IContainer container, PdfMission mission) =>
        container.BorderTop(1).BorderColor(PdfPalette.Line).PaddingTop(8).Column(column =>
        {
            column.Spacing(5);
            column.Item().Row(row =>
            {
                row.ConstantItem(90).Element(c => PillarChip(c, mission.Pillar));
                row.RelativeItem().PaddingLeft(10).AlignMiddle().Text(mission.Title).Bold();
            });
            if (!mission.Done)
            {
                column.Item().Text("Not finished yet.").FontColor(PdfPalette.Muted);
            }

            if (!string.IsNullOrWhiteSpace(mission.Reflection))
            {
                column.Item().Text($"What surprised me: {mission.Reflection}");
            }

            if (mission.Photos.Count > 0)
            {
                column.Item().Row(row =>
                {
                    row.Spacing(8);
                    foreach (var photo in mission.Photos)
                    {
                        // Re-encoded at a modest resolution, which keeps the file small.
                        row.RelativeItem().Height(_photoHeight).Image(Image.FromBinaryData(photo)).FitArea()
                            .WithRasterDpi(_photoDpi).WithCompressionQuality(ImageCompressionQuality.Medium);
                    }

                    for (var empty = mission.Photos.Count; empty < PortfolioPdfLimits.MaxPhotosPerMission; empty++)
                    {
                        row.RelativeItem();
                    }
                });
            }

            if (mission.VoiceNotes > 0)
            {
                column.Item().Text(mission.VoiceNotes == 1 ? "Voice note" : $"Voice note x{mission.VoiceNotes}").Italic().FontColor(PdfPalette.Muted);
            }
        });

    /// <summary>The pillar's name in its colour. The name is text, so colour is never the only signal.</summary>
    private static void PillarChip(IContainer container, Pillar pillar) =>
        container.Background(PdfPalette.For(pillar)).PaddingVertical(2).AlignCenter().Text(pillar.ToString()).Bold().FontSize(10);
}
