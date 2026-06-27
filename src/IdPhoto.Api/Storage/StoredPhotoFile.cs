namespace IdPhoto.Api.Storage;

public sealed record StoredPhotoFile(
    string RelativePath,
    string AbsolutePath,
    long ByteSize,
    string Sha256);
