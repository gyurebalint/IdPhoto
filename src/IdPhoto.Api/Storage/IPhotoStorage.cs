namespace IdPhoto.Api.Storage;

public interface IPhotoStorage
{
    Task<StoredPhotoFile> SaveAsync(
        Guid publicId,
        DateTimeOffset createdAtUtc,
        string folder,
        string fileName,
        Stream content,
        CancellationToken cancellationToken);

    FileStream OpenRead(string relativePath);
}
