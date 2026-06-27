using IdPhoto.Processing;
using SkiaSharp;

namespace IdPhoto.Tests;

public sealed class SkiaPhotoPreviewGeneratorTests
{
    [Fact]
    public void GeneratePreview_ReturnsConfiguredPreviewSize()
    {
        var generator = new SkiaPhotoPreviewGenerator();
        using var original = CreateTestImage(1000, 1400);

        var preview = generator.GeneratePreview(
            original,
            new CropRectangle(150, 100, 700, 900),
            HungarianIdPhotoSettings.Default.Preview);

        Assert.Equal("image/jpeg", preview.ContentType);
        Assert.Equal(HungarianIdPhotoSettings.Default.Preview.Width, preview.Width);
        Assert.Equal(HungarianIdPhotoSettings.Default.Preview.Height, preview.Height);
        Assert.NotEmpty(preview.Bytes);

        using var decoded = SKBitmap.Decode(preview.Bytes);
        Assert.Equal(HungarianIdPhotoSettings.Default.Preview.Width, decoded.Width);
        Assert.Equal(HungarianIdPhotoSettings.Default.Preview.Height, decoded.Height);
    }

    [Fact]
    public void GenerateDigitalOutput_ReturnsConfiguredDigitalSize()
    {
        var generator = new SkiaPhotoPreviewGenerator();
        using var original = CreateTestImage(1000, 1400);

        var digital = generator.GenerateDigitalOutput(
            original,
            new CropRectangle(150, 100, 700, 900),
            HungarianIdPhotoSettings.Default.Digital);

        Assert.Equal("image/jpeg", digital.ContentType);
        Assert.Equal(HungarianIdPhotoSettings.Default.Digital.Width, digital.Width);
        Assert.Equal(HungarianIdPhotoSettings.Default.Digital.Height, digital.Height);
        Assert.NotEmpty(digital.Bytes);

        using var decoded = SKBitmap.Decode(digital.Bytes);
        Assert.Equal(HungarianIdPhotoSettings.Default.Digital.Width, decoded.Width);
        Assert.Equal(HungarianIdPhotoSettings.Default.Digital.Height, decoded.Height);
    }

    [Fact]
    public void GeneratePrintSheet_ReturnsConfiguredSheetSize()
    {
        var generator = new SkiaPhotoPreviewGenerator();
        using var original = CreateTestImage(1000, 1400);

        var printSheet = generator.GeneratePrintSheet(
            original,
            new CropRectangle(150, 100, 700, 900),
            HungarianIdPhotoSettings.Default.Digital,
            HungarianIdPhotoSettings.Default.PrintSheet);

        Assert.Equal("image/jpeg", printSheet.ContentType);
        Assert.Equal(HungarianIdPhotoSettings.Default.PrintSheet.Width, printSheet.Width);
        Assert.Equal(HungarianIdPhotoSettings.Default.PrintSheet.Height, printSheet.Height);
        Assert.NotEmpty(printSheet.Bytes);

        using var decoded = SKBitmap.Decode(printSheet.Bytes);
        Assert.Equal(HungarianIdPhotoSettings.Default.PrintSheet.Width, decoded.Width);
        Assert.Equal(HungarianIdPhotoSettings.Default.PrintSheet.Height, decoded.Height);
    }

    [Fact]
    public void GeneratePrintSheet_RendersImageContentAtEachCopyRectangle()
    {
        var generator = new SkiaPhotoPreviewGenerator();
        using var original = CreateTestImage(1000, 1400);

        var printSheet = generator.GeneratePrintSheet(
            original,
            new CropRectangle(150, 100, 700, 900),
            HungarianIdPhotoSettings.Default.Digital,
            HungarianIdPhotoSettings.Default.PrintSheet);

        using var decoded = SKBitmap.Decode(printSheet.Bytes);
        foreach (var rectangle in PrintSheetLayout.CalculateCopyRectangles(HungarianIdPhotoSettings.Default.PrintSheet))
        {
            var center = decoded.GetPixel(rectangle.X + rectangle.Width / 2, rectangle.Y + rectangle.Height / 2);

            Assert.False(IsNearWhite(center));
        }
    }

    [Fact]
    public void PrintSheetLayout_ReturnsFourCenteredCopyRectangles()
    {
        var settings = HungarianIdPhotoSettings.Default.PrintSheet;

        var rectangles = PrintSheetLayout.CalculateCopyRectangles(settings);

        Assert.Equal(settings.CopyCount, rectangles.Count);
        Assert.All(rectangles, rectangle =>
        {
            Assert.Equal(settings.PhotoWidth, rectangle.Width);
            Assert.Equal(settings.PhotoHeight, rectangle.Height);
            Assert.True(rectangle.X >= 0);
            Assert.True(rectangle.Y >= 0);
            Assert.True(rectangle.X + rectangle.Width <= settings.Width);
            Assert.True(rectangle.Y + rectangle.Height <= settings.Height);
        });
        Assert.Equal(rectangles[0].Y, rectangles[1].Y);
        Assert.Equal(rectangles[2].Y, rectangles[3].Y);
        Assert.Equal(rectangles[0].X, rectangles[2].X);
        Assert.Equal(rectangles[1].X, rectangles[3].X);
    }

    [Fact]
    public void GeneratePreview_ThrowsWhenCropAspectRatioIsInvalid()
    {
        var generator = new SkiaPhotoPreviewGenerator();
        using var original = CreateTestImage(1000, 1400);

        Assert.Throws<ArgumentException>(() => generator.GeneratePreview(
            original,
            new CropRectangle(100, 100, 500, 500),
            HungarianIdPhotoSettings.Default.Preview));
    }

    [Fact]
    public void GenerateDigitalOutput_ThrowsWhenCropIsOutsideImageBounds()
    {
        var generator = new SkiaPhotoPreviewGenerator();
        using var original = CreateTestImage(1000, 1400);

        Assert.Throws<ArgumentOutOfRangeException>(() => generator.GenerateDigitalOutput(
            original,
            new CropRectangle(500, 700, 700, 900),
            HungarianIdPhotoSettings.Default.Digital));
    }

    [Fact]
    public void HungarianIdPhotoSettings_DefaultContainsMilestoneOneOutputSizes()
    {
        var settings = HungarianIdPhotoSettings.Default;

        Assert.Equal(new AspectRatioSettings(35, 45), settings.CropRatio);
        Assert.Equal(new ImageExportSettings(700, 900, 90), settings.Preview);
        Assert.Equal(new ImageExportSettings(827, 1063, 92), settings.Digital);
        Assert.Equal(new PrintSheetSettings(1181, 1772, 300, 4, 413, 531, 92), settings.PrintSheet);
    }

    private static MemoryStream CreateTestImage(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);

        canvas.Clear(new SKColor(245, 245, 245));
        using var paint = new SKPaint
        {
            Color = new SKColor(30, 90, 120),
            IsAntialias = true
        };

        canvas.DrawOval(new SKRect(330, 160, 670, 500), paint);
        canvas.DrawRect(new SKRect(250, 520, 750, 1200), paint);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);

        return new MemoryStream(data.ToArray());
    }

    private static bool IsNearWhite(SKColor color)
    {
        return color.Red > 240 && color.Green > 240 && color.Blue > 240;
    }
}
