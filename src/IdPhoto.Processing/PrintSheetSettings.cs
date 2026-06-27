namespace IdPhoto.Processing;

public sealed record PrintSheetSettings(
    int Width,
    int Height,
    int Dpi,
    int CopyCount,
    int PhotoWidth,
    int PhotoHeight,
    int JpegQuality);
