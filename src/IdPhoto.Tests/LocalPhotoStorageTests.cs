using IdPhoto.Api.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

namespace IdPhoto.Tests;

public sealed class LocalPhotoStorageTests
{
    [Theory]
    [InlineData("original", "original.jpg")]
    [InlineData("preview", "preview.jpg")]
    [InlineData("digital", "digital.jpg")]
    [InlineData("print-sheet", "print-sheet.jpg")]
    public async Task SaveAsync_StoresRelativePathUnderExpectedJobFolder(string folder, string fileName)
    {
        using var temp = new TemporaryDirectory();
        var storage = CreateStorage(temp.Path);
        var publicId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var createdAtUtc = new DateTimeOffset(2026, 6, 27, 12, 0, 0, TimeSpan.Zero);
        await using var content = new MemoryStream([1, 2, 3, 4]);

        var stored = await storage.SaveAsync(publicId, createdAtUtc, folder, fileName, content, CancellationToken.None);

        var expectedRelativePath = Path.Combine(
            "photo-jobs",
            "2026",
            "06",
            publicId.ToString("N"),
            folder,
            fileName);
        Assert.Equal(expectedRelativePath, stored.RelativePath);
        Assert.False(Path.IsPathRooted(stored.RelativePath));
        Assert.StartsWith(temp.Path, stored.AbsolutePath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(stored.AbsolutePath));
        Assert.Equal(4, stored.ByteSize);
    }

    [Theory]
    [InlineData("../preview")]
    [InlineData("preview/sub")]
    [InlineData("")]
    public async Task SaveAsync_RejectsUnsafeFolderNames(string folder)
    {
        using var temp = new TemporaryDirectory();
        var storage = CreateStorage(temp.Path);
        await using var content = new MemoryStream([1]);

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            folder,
            "file.jpg",
            content,
            CancellationToken.None));
    }

    [Theory]
    [InlineData("../file.jpg")]
    [InlineData("nested/file.jpg")]
    [InlineData("")]
    public async Task SaveAsync_RejectsUnsafeFileNames(string fileName)
    {
        using var temp = new TemporaryDirectory();
        var storage = CreateStorage(temp.Path);
        await using var content = new MemoryStream([1]);

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "preview",
            fileName,
            content,
            CancellationToken.None));
    }

    [Fact]
    public void OpenRead_RejectsPathsOutsideStorageRoot()
    {
        using var temp = new TemporaryDirectory();
        var storage = CreateStorage(temp.Path);

        Assert.Throws<InvalidOperationException>(() => storage.OpenRead(Path.Combine("..", "outside.jpg")));
    }

    private static LocalPhotoStorage CreateStorage(string rootPath)
    {
        return new LocalPhotoStorage(
            Options.Create(new PhotoStorageOptions { RootPath = rootPath }),
            new TestWebHostEnvironment(rootPath));
    }

    private sealed class TestWebHostEnvironment(string contentRootPath) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "IdPhoto.Tests";

        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();

        public string WebRootPath { get; set; } = contentRootPath;

        public string EnvironmentName { get; set; } = "Development";

        public string ContentRootPath { get; set; } = contentRootPath;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"idphoto-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
