namespace IdPhoto.Processing;

public sealed record ImageExportSettings(
    int Width,
    int Height,
    int JpegQuality);
