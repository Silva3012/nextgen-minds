using QuestPDF.Drawing.Exceptions;
using QuestPDF.Infrastructure;

namespace NextGenMinds.Api.Modules.Portfolio.Pdf;

/// <summary>Checks stored photo bytes before they go into a document: one file that cannot be decoded must not fail the whole PDF.</summary>
public static class PdfPhotos
{
    public static bool CanDecode(byte[] bytes)
    {
        try
        {
            using var image = Image.FromBinaryData(bytes);
            return true;
        }
        catch (DocumentComposeException)
        {
            return false;
        }
    }
}
