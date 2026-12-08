using DocForce.Domain.Common;
using DocForce.Share;

namespace DocForce.Domain.Documents;

public class DocumentError : BaseError
{
    public DocumentError(string code, string description, ErrorType errorType) : base(code, description, errorType)
    {
    }
    public static DocumentError AlreadyDeleted() => new(
        "Document.Delete",
        $"This document is already deleted",
        ErrorType.BadRequest);

    public static DocumentError SlugTaken() => new(
        "Document.Slug",
        $"This slug is already taken",
        ErrorType.BadRequest);

    public static DocumentError SlugInvalid() => new(
        "Document.Slug",
        $"Invalid slug format",
        ErrorType.BadRequest);

    public static DocumentError SlugTooLong() => new(
        "Document.Slug",
        $"The Slug cannot be longer than {Constants.DocumentSlugMaxLength} characters",
        ErrorType.BadRequest);

    public static DocumentError TitleTooLong() => new(
        "VersionDocument.Title",
        $"The Title cannot be longer than {Constants.DocumentVersionTitleMaxLength} characters",
        ErrorType.BadRequest);

    public static DocumentError TitleTooShort() => new(
        "VersionDocument.Title",
        $"The Title cannot be shorter than {Constants.DocumentVersionTitleMinLength} characters",
        ErrorType.BadRequest);

    public static DocumentError ContentTooLong() => new(
        "VersionDocument.Content",
        $"The Content cannot be longer than {Constants.DocumentVersionContentMaxLength} characters",
        ErrorType.BadRequest);
}
