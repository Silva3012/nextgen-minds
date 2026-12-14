using NextGenMinds.Api.Modules.Portfolio.Model;

namespace NextGenMinds.Api.Modules.Portfolio.Evidence;

/// <summary>The rules for an upload request and a reflection that need no database. Messages are written for a child.</summary>
public sealed class EvidenceValidator(ReflectionScreen reflectionScreen)
{
    public EvidenceValidation ValidateUpload(UploadUrlRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var codes = new Dictionary<string, string>();

        var kindKnown = Enum.TryParse<EvidenceKind>(request.Kind, ignoreCase: true, out var kind)
            && Enum.IsDefined(kind)
            && !int.TryParse(request.Kind, out _);
        if (!kindKnown)
        {
            Fail(EvidenceFields.Kind, "Pick a photo or a voice note.", EvidenceErrorCodes.KindInvalid);
        }

        var contentType = EvidenceRules.NormaliseContentType(request.ContentType ?? string.Empty);
        if (kindKnown && !EvidenceRules.IsAllowedContentType(kind, contentType))
        {
            Fail(
                EvidenceFields.ContentType,
                kind == EvidenceKind.Photo ? "That kind of picture does not work. Try taking it again." : "That kind of sound does not work.",
                EvidenceErrorCodes.ContentTypeNotAllowed);
        }

        if (request.SizeBytes <= 0)
        {
            Fail(EvidenceFields.SizeBytes, "That file looks empty.", EvidenceErrorCodes.SizeRequired);
        }
        else if (kindKnown && request.SizeBytes > EvidenceRules.MaxBytes(kind))
        {
            Fail(
                EvidenceFields.SizeBytes,
                kind == EvidenceKind.Photo ? "That photo is too big." : "That voice note is too big.",
                EvidenceErrorCodes.SizeTooLarge);
        }

        return new EvidenceValidation(errors, codes, kindKnown ? kind : default, contentType);

        void Fail(string field, string message, string code)
        {
            errors[field] = [message];
            codes[field] = code;
        }
    }

    public EvidenceValidation ValidateReflection(ReflectionRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var codes = new Dictionary<string, string>();
        var text = request.Text?.Trim() ?? string.Empty;

        if (text.Length > ReflectionRules.MaxLength)
        {
            errors[EvidenceFields.Text] = [$"Keep it to {ReflectionRules.MaxLength} letters or less."];
            codes[EvidenceFields.Text] = EvidenceErrorCodes.ReflectionTooLong;
        }
        else if (text.Length > 0 && reflectionScreen.Check(text) is { } code)
        {
            errors[EvidenceFields.Text] = [code == EvidenceErrorCodes.ReflectionPersonalDetails
                ? "Please leave out numbers, emails and web links. Tell us what surprised you."
                : "Let's try something safer. Tell us what else surprised you."];
            codes[EvidenceFields.Text] = code;
        }

        return new EvidenceValidation(errors, codes, Text: text);
    }
}
