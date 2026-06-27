namespace IdPhoto.Contracts;

public sealed record PhotoFileResponse(
    long Id,
    PhotoFileKindDto Kind,
    string ContentType,
    string FileName,
    long ByteSize,
    int PixelWidth,
    int PixelHeight);
