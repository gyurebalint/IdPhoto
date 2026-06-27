using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace IdPhoto.Api.Storage;

public sealed class LocalPhotoStorage(IOptions<PhotoStorageOptions> options, IWebHostEnvironment environment) : IPhotoStorage
{
    private readonly string rootPath = Path.GetFullPath(
        Path.IsPathRooted(options.Value.RootPath)
            ? options.Value.RootPath
            : Path.Combine(environment.ContentRootPath, options.Value.RootPath));

    public async Task<StoredPhotoFile> SaveAsync(
        Guid publicId,
        DateTimeOffset createdAtUtc,
        string folder,
        string fileName,
        Stream content,
        CancellationToken cancellationToken)
    {
        ValidatePathPart(folder, nameof(folder));
        ValidatePathPart(fileName, nameof(fileName));

        var relativePath = Path.Combine(
            "photo-jobs",
            createdAtUtc.UtcDateTime.ToString("yyyy"),
            createdAtUtc.UtcDateTime.ToString("MM"),
            publicId.ToString("N"),
            folder,
            fileName);

        var absolutePath = ResolvePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        await using (var output = File.Create(absolutePath))
        {
            await content.CopyToAsync(output, cancellationToken);
        }

        await using var savedFile = File.OpenRead(absolutePath);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(savedFile, cancellationToken)).ToLowerInvariant();
        var size = new FileInfo(absolutePath).Length;

        return new StoredPhotoFile(relativePath, absolutePath, size, hash);
    }

    public FileStream OpenRead(string relativePath)
    {
        var absolutePath = ResolvePath(relativePath);

        return File.OpenRead(absolutePath);
    }

    private static void ValidatePathPart(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value is "." or ".."
            || Path.IsPathRooted(value)
            || value.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) >= 0)
        {
            throw new ArgumentException("Storage path parts must be simple folder or file names.", parameterName);
        }
    }

    private string ResolvePath(string relativePath)
    {
        var absolutePath = Path.GetFullPath(Path.Combine(rootPath, relativePath));
        var normalizedRoot = rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? rootPath
            : rootPath + Path.DirectorySeparatorChar;

        if (!absolutePath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Storage path resolved outside of the configured root.");
        }

        return absolutePath;
    }
}
