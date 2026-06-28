namespace IdPhoto.Contracts;

public sealed record PhotoJobResponse(
    long PhotoJobId,
    Guid PublicId,
    PhotoJobStatusDto Status,
    string TargetDocumentType,
    int OutputWidthRatio,
    int OutputHeightRatio,
    CropResponse? Crop,
    PhotoFileResponse? OriginalFile,
    PhotoFileResponse? PreviewFile,
    PhotoFileResponse? DigitalOutputFile,
    PhotoFileResponse? PrintSheetFile,
    bool HasDigitalOutput,
    bool HasPrintSheet,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string? FailureReason)
{
    public IReadOnlyList<QualityWarningResponse> Warnings { get; init; } = [];
}
