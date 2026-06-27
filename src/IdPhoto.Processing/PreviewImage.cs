namespace IdPhoto.Processing;

public sealed record PreviewImage(
    byte[] Bytes,
    string ContentType,
    int Width,
    int Height);
