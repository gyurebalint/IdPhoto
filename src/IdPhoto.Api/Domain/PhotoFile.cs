namespace IdPhoto.Api.Domain;

public sealed class PhotoFile
{
    public long Id { get; set; }

    public long PhotoJobId { get; set; }

    public PhotoJob PhotoJob { get; set; } = null!;

    public PhotoFileKind Kind { get; set; }

    public string StoragePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public long ByteSize { get; set; }

    public int PixelWidth { get; set; }

    public int PixelHeight { get; set; }

    public int? SourceCropX { get; set; }

    public int? SourceCropY { get; set; }

    public int? SourceCropWidth { get; set; }

    public int? SourceCropHeight { get; set; }

    public string Sha256 { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
