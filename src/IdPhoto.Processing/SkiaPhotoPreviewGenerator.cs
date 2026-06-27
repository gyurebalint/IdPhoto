using SkiaSharp;

namespace IdPhoto.Processing;

public sealed class SkiaPhotoPreviewGenerator : IPhotoPreviewGenerator
{
    public ImageMetadata Inspect(Stream imageStream)
    {
        using var bitmap = DecodeOrientedBitmap(imageStream);

        return new ImageMetadata(bitmap.Width, bitmap.Height);
    }

    public PreviewImage GeneratePreview(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings settings)
    {
        return GenerateCroppedJpeg(originalImageStream, crop, settings);
    }

    public PreviewImage GenerateDigitalOutput(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings settings)
    {
        return GenerateCroppedJpeg(originalImageStream, crop, settings);
    }

    public PreviewImage GeneratePrintSheet(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings digitalSettings,
        PrintSheetSettings printSheetSettings)
    {
        using var idPhoto = GenerateCroppedBitmap(originalImageStream, crop, digitalSettings.Width, digitalSettings.Height);
        using var sheet = new SKBitmap(
            printSheetSettings.Width,
            printSheetSettings.Height,
            idPhoto.ColorType,
            idPhoto.AlphaType);

        using (var canvas = new SKCanvas(sheet))
        {
            canvas.Clear(SKColors.White);

            foreach (var rectangle in PrintSheetLayout.CalculateCopyRectangles(printSheetSettings))
            {
                var destination = new SKRect(
                    rectangle.X,
                    rectangle.Y,
                    rectangle.X + rectangle.Width,
                    rectangle.Y + rectangle.Height);

                canvas.DrawBitmap(idPhoto, destination);
            }
        }

        using var image = SKImage.FromBitmap(sheet);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, printSheetSettings.JpegQuality);

        return new PreviewImage(data.ToArray(), "image/jpeg", printSheetSettings.Width, printSheetSettings.Height);
    }

    private static PreviewImage GenerateCroppedJpeg(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings settings)
    {
        using var resized = GenerateCroppedBitmap(originalImageStream, crop, settings.Width, settings.Height);
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, settings.JpegQuality);

        return new PreviewImage(data.ToArray(), "image/jpeg", settings.Width, settings.Height);
    }

    private static SKBitmap GenerateCroppedBitmap(
        Stream originalImageStream,
        CropRectangle crop,
        int outputWidth,
        int outputHeight)
    {
        using var source = DecodeOrientedBitmap(originalImageStream);
        var metadata = new ImageMetadata(source.Width, source.Height);

        if (!crop.IsValidFor(metadata))
        {
            throw new ArgumentOutOfRangeException(nameof(crop), "Crop rectangle is outside the original image bounds.");
        }

        var cropRatio = HungarianIdPhotoSettings.Default.CropRatio;
        if (!crop.HasAspectRatio(cropRatio.Width, cropRatio.Height))
        {
            throw new ArgumentException("Crop rectangle must match the requested output aspect ratio.", nameof(crop));
        }

        using var cropped = new SKBitmap(crop.Width, crop.Height, source.ColorType, source.AlphaType);
        using (var canvas = new SKCanvas(cropped))
        {
            var sourceRect = new SKRect(crop.X, crop.Y, crop.X + crop.Width, crop.Y + crop.Height);
            var destinationRect = new SKRect(0, 0, crop.Width, crop.Height);

            canvas.DrawBitmap(source, sourceRect, destinationRect);
        }

        using var resized = cropped.Resize(
            new SKImageInfo(outputWidth, outputHeight, cropped.ColorType, cropped.AlphaType),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        if (resized is null)
        {
            throw new InvalidOperationException("Failed to resize generated image.");
        }

        var output = resized.Copy();
        resized.Dispose();

        return output;
    }

    private static SKBitmap DecodeOrientedBitmap(Stream imageStream)
    {
        if (imageStream.CanSeek)
        {
            imageStream.Position = 0;
        }

        using var codec = SKCodec.Create(imageStream)
            ?? throw new InvalidOperationException("The uploaded file is not a supported image.");

        using var decoded = SKBitmap.Decode(codec)
            ?? throw new InvalidOperationException("The uploaded image could not be decoded.");

        return ApplyOrientation(decoded, codec.EncodedOrigin);
    }

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return source.Copy();
        }

        var swapsDimensions = origin is SKEncodedOrigin.LeftTop
            or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;

        var destination = new SKBitmap(
            swapsDimensions ? source.Height : source.Width,
            swapsDimensions ? source.Width : source.Height,
            source.ColorType,
            source.AlphaType);

        using var canvas = new SKCanvas(destination);

        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Scale(-1, 1);
                canvas.Translate(-source.Width, 0);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.RotateDegrees(180, source.Width / 2f, source.Height / 2f);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Scale(1, -1);
                canvas.Translate(0, -source.Height);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.RotateDegrees(90);
                canvas.Translate(0, -source.Height);
                break;
            case SKEncodedOrigin.RightTop:
                canvas.RotateDegrees(90);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.RotateDegrees(270);
                canvas.Translate(-source.Width, 0);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.RotateDegrees(270);
                canvas.Scale(-1, 1);
                canvas.Translate(-source.Width, -source.Height);
                break;
        }

        canvas.DrawBitmap(source, 0, 0);

        return destination;
    }
}
