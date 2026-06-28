using SkiaSharp;

namespace IdPhoto.Processing;

public sealed class SkiaPhotoQualityAnalyzer : IPhotoQualityAnalyzer
{
    private const int MaxAnalysisSize = 256;

    public ImageQualityAnalysis Analyze(Stream imageStream, CropRectangle? crop = null)
    {
        using var source = DecodeBitmap(imageStream);
        using var analysisSource = crop is null
            ? source.Copy()
            : CropBitmap(source, crop);
        using var bitmap = ResizeForAnalysis(analysisSource);
        var luminance = new double[bitmap.Width * bitmap.Height];

        var sum = 0d;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                var value = ToLuminance(color);
                luminance[y * bitmap.Width + x] = value;
                sum += value;
            }
        }

        var average = sum / luminance.Length;
        var variance = 0d;
        foreach (var value in luminance)
        {
            var delta = value - average;
            variance += delta * delta;
        }

        var contrast = Math.Sqrt(variance / luminance.Length);
        var sharpness = CalculateLaplacianVariance(luminance, bitmap.Width, bitmap.Height);

        return new ImageQualityAnalysis(average, contrast, sharpness);
    }

    private static SKBitmap CropBitmap(SKBitmap source, CropRectangle crop)
    {
        var metadata = new ImageMetadata(source.Width, source.Height);
        if (!crop.IsValidFor(metadata))
        {
            throw new ArgumentOutOfRangeException(nameof(crop), "Crop rectangle is outside the image bounds.");
        }

        var cropped = new SKBitmap(crop.Width, crop.Height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(cropped);
        var sourceRect = new SKRect(crop.X, crop.Y, crop.X + crop.Width, crop.Y + crop.Height);
        var destinationRect = new SKRect(0, 0, crop.Width, crop.Height);
        canvas.DrawBitmap(source, sourceRect, destinationRect);

        return cropped;
    }

    private static SKBitmap DecodeBitmap(Stream imageStream)
    {
        if (imageStream.CanSeek)
        {
            imageStream.Position = 0;
        }

        return SKBitmap.Decode(imageStream)
            ?? throw new InvalidOperationException("The image could not be decoded for quality analysis.");
    }

    private static SKBitmap ResizeForAnalysis(SKBitmap source)
    {
        var scale = Math.Min(1d, MaxAnalysisSize / (double)Math.Max(source.Width, source.Height));
        if (scale >= 1d)
        {
            return source.Copy();
        }

        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        using var resized = source.Resize(
            new SKImageInfo(width, height, source.ColorType, source.AlphaType),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        if (resized is null)
        {
            throw new InvalidOperationException("The image could not be resized for quality analysis.");
        }

        return resized.Copy();
    }

    private static double ToLuminance(SKColor color)
    {
        return 0.2126 * color.Red + 0.7152 * color.Green + 0.0722 * color.Blue;
    }

    private static double CalculateLaplacianVariance(double[] luminance, int width, int height)
    {
        if (width < 3 || height < 3)
        {
            return 0;
        }

        var values = new List<double>((width - 2) * (height - 2));
        var sum = 0d;

        for (var y = 1; y < height - 1; y++)
        {
            for (var x = 1; x < width - 1; x++)
            {
                var center = luminance[y * width + x];
                var laplacian =
                    (4 * center)
                    - luminance[y * width + x - 1]
                    - luminance[y * width + x + 1]
                    - luminance[(y - 1) * width + x]
                    - luminance[(y + 1) * width + x];

                values.Add(laplacian);
                sum += laplacian;
            }
        }

        var average = sum / values.Count;
        var variance = 0d;
        foreach (var value in values)
        {
            var delta = value - average;
            variance += delta * delta;
        }

        return variance / values.Count;
    }
}
