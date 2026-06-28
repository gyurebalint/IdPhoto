namespace IdPhoto.Api.Domain;

public sealed class PhotoJob
{
    public long Id { get; set; }

    public Guid PublicId { get; set; } = Guid.NewGuid();

    public PhotoJobStatus Status { get; set; } = PhotoJobStatus.Uploaded;

    public long? OriginalFileId { get; set; }

    public PhotoFile? OriginalFile { get; set; }

    public long? PreviewFileId { get; set; }

    public PhotoFile? PreviewFile { get; set; }

    public long? DigitalOutputFileId { get; set; }

    public PhotoFile? DigitalOutputFile { get; set; }

    public long? PrintSheetFileId { get; set; }

    public PhotoFile? PrintSheetFile { get; set; }

    public string TargetDocumentType { get; set; } = "HungarianId";

    public int OutputWidthRatio { get; set; } = 35;

    public int OutputHeightRatio { get; set; } = 45;

    public int? CropX { get; set; }

    public int? CropY { get; set; }

    public int? CropWidth { get; set; }

    public int? CropHeight { get; set; }

    public DateTimeOffset? CropUpdatedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? FailureReason { get; set; }

    public List<PhotoFile> Files { get; set; } = [];
}
