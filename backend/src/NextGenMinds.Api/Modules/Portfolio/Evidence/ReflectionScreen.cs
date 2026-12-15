using System.Text;
using NextGenMinds.Api.Shared.Safety;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>
/// Screens "What surprised you?" like "something I noticed" (blocked activity terms, the shared <see cref="BlockedTermScreen"/>),
/// and also refuses digits, email addresses and links (<see cref="ContactDetails"/>), so a child cannot type a phone number,
/// an address or a website. It cannot catch every way of spelling these out (for example "at gmail dot com"); parents see everything in M4.
/// </summary>
public sealed class ReflectionScreen(BlockedTermScreen blockedTerms)
{
    /// <summary>The field code to answer with, or null when the text is fine.</summary>
    public string? Check(string text)
    {
        // Compatibility normalisation folds full-width digits to plain ones before we look.
        var folded = text.Normalize(NormalizationForm.FormKC);
        if (folded.Any(char.IsDigit) || ContactDetails.ContainsEmailOrLink(text))
        {
            return EvidenceErrorCodes.ReflectionPersonalDetails;
        }

        return blockedTerms.IsAllowed(text) ? null : EvidenceErrorCodes.ReflectionNotAllowed;
    }
}
