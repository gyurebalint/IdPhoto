namespace IdPhoto.Contracts;

public sealed record CreatePhotoJobResponse(
    long PhotoJobId,
    Guid PublicId,
    PhotoJobStatusDto Status,
    PhotoFileResponse OriginalFile);
