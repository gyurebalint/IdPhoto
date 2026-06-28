using IdPhoto.Api.Domain;
using IdPhoto.Api.Quality;
using IdPhoto.Api.Storage;
using IdPhoto.Processing;
using SkiaSharp;

namespace IdPhoto.Tests;

public sealed class PhotoQualityWarningEvaluatorTests
{
    private readonly PhotoQualityWarningEvaluator evaluator = new();

    [Fact]
    public void Evaluate_ReturnsNoWarnings_WhenImageCropAndOutputsAreFresh()
    {
        var cropUpdatedAt = DateTimeOffset.UtcNow;
        var job = CreateJob(
            originalWidth: 1000,
            originalHeight: 1300,
            cropX: 90,
            cropY: 100,
            cropWidth: 827,
            cropHeight: 1063,
            cropUpdatedAt: cropUpdatedAt,
            digitalCreatedAt: cropUpdatedAt.AddMinutes(1),
            printSheetCreatedAt: cropUpdatedAt.AddMinutes(1));

        var warnings = evaluator.Evaluate(job);

        Assert.Empty(warnings);
    }

    [Fact]
    public void Evaluate_Warns_WhenOriginalImageIsBelowPrintTargetSize()
    {
        var job = CreateJob(
            originalWidth: 400,
            originalHeight: 500,
            cropX: 60,
            cropY: 60,
            cropWidth: 350,
            cropHeight: 450);

        var warnings = evaluator.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.OriginalResolutionLow);
    }

    [Fact]
    public void Evaluate_Warns_WhenSelectedCropIsBelowPrintTargetSize()
    {
        var job = CreateJob(
            originalWidth: 1200,
            originalHeight: 1600,
            cropX: 250,
            cropY: 250,
            cropWidth: 400,
            cropHeight: 514);

        var warnings = evaluator.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.CropPrintResolutionLow);
    }

    [Fact]
    public void Evaluate_AddsInfo_WhenSelectedCropIsPrintReadyButBelowDigitalTarget()
    {
        var job = CreateJob(
            originalWidth: 1200,
            originalHeight: 1600,
            cropX: 250,
            cropY: 250,
            cropWidth: 549,
            cropHeight: 706);

        var warnings = evaluator.Evaluate(job);

        var warning = Assert.Single(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.CropDigitalUpscale);
        Assert.Equal(IdPhoto.Contracts.QualityWarningSeverityDto.Info, warning.Severity);
        Assert.Contains("enough for 300 DPI print", warning.Message);
    }

    [Fact]
    public void Evaluate_Warns_WhenCropTouchesEdgeMarginBoundary()
    {
        var job = CreateJob(
            originalWidth: 1200,
            originalHeight: 1600,
            cropX: 36,
            cropY: 200,
            cropWidth: 827,
            cropHeight: 1063);

        var warnings = evaluator.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.CropNearEdge);
    }

    [Fact]
    public void Evaluate_Warns_WhenOutputsWereGeneratedBeforeLatestCrop()
    {
        var cropUpdatedAt = DateTimeOffset.UtcNow;
        var job = CreateJob(
            originalWidth: 1000,
            originalHeight: 1300,
            cropX: 90,
            cropY: 100,
            cropWidth: 827,
            cropHeight: 1063,
            cropUpdatedAt: cropUpdatedAt,
            digitalCreatedAt: cropUpdatedAt.AddMinutes(-1),
            printSheetCreatedAt: cropUpdatedAt.AddMinutes(-1),
            outputCropX: 80,
            outputCropY: 100,
            outputCropWidth: 827,
            outputCropHeight: 1063);

        var warnings = evaluator.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.DigitalOutputStale);
        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.PrintSheetStale);
    }

    [Fact]
    public void Evaluate_DoesNotWarn_WhenOutputsAreOlderButMatchCurrentCrop()
    {
        var cropUpdatedAt = DateTimeOffset.UtcNow;
        var job = CreateJob(
            originalWidth: 1000,
            originalHeight: 1300,
            cropX: 90,
            cropY: 100,
            cropWidth: 827,
            cropHeight: 1063,
            cropUpdatedAt: cropUpdatedAt,
            digitalCreatedAt: cropUpdatedAt.AddMinutes(-1),
            printSheetCreatedAt: cropUpdatedAt.AddMinutes(-1),
            outputCropX: 90,
            outputCropY: 100,
            outputCropWidth: 827,
            outputCropHeight: 1063);

        var warnings = evaluator.Evaluate(job);

        Assert.DoesNotContain(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.DigitalOutputStale);
        Assert.DoesNotContain(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.PrintSheetStale);
    }

    [Fact]
    public void Evaluate_Warns_WhenImageIsVeryDark()
    {
        using var image = TestImageFile.CreateSolid(600, 700, new SKColor(35, 35, 35));
        var evaluatorWithAnalysis = new PhotoQualityWarningEvaluator(new TestPhotoStorage(), new SkiaPhotoQualityAnalyzer());
        var job = CreateJob(originalWidth: 600, originalHeight: 700, storagePath: image.Path);

        var warnings = evaluatorWithAnalysis.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.ImageTooDark);
    }

    [Fact]
    public void Evaluate_AnalyzesSelectedCrop_WhenCropExists()
    {
        using var image = TestImageFile.CreateSplitBrightness(600, 700);
        var evaluatorWithAnalysis = new PhotoQualityWarningEvaluator(new TestPhotoStorage(), new SkiaPhotoQualityAnalyzer());
        var job = CreateJob(
            originalWidth: 600,
            originalHeight: 700,
            cropX: 0,
            cropY: 0,
            cropWidth: 300,
            cropHeight: 386,
            storagePath: image.Path);

        var warnings = evaluatorWithAnalysis.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.ImageTooDark);
        Assert.DoesNotContain(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.ImageTooBright);
    }


    [Fact]
    public void Evaluate_Warns_WhenImageIsVeryBright()
    {
        using var image = TestImageFile.CreateSolid(600, 700, new SKColor(240, 240, 240));
        var evaluatorWithAnalysis = new PhotoQualityWarningEvaluator(new TestPhotoStorage(), new SkiaPhotoQualityAnalyzer());
        var job = CreateJob(originalWidth: 600, originalHeight: 700, storagePath: image.Path);

        var warnings = evaluatorWithAnalysis.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.ImageTooBright);
    }

    [Fact]
    public void Evaluate_Warns_WhenImageHasLowContrast()
    {
        using var image = TestImageFile.CreateSolid(600, 700, new SKColor(128, 128, 128));
        var evaluatorWithAnalysis = new PhotoQualityWarningEvaluator(new TestPhotoStorage(), new SkiaPhotoQualityAnalyzer());
        var job = CreateJob(originalWidth: 600, originalHeight: 700, storagePath: image.Path);

        var warnings = evaluatorWithAnalysis.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.ImageLowContrast);
    }

    [Fact]
    public void Evaluate_Warns_WhenImageHasContrastButLowSharpness()
    {
        using var image = TestImageFile.CreateHorizontalGradient(600, 700);
        var evaluatorWithAnalysis = new PhotoQualityWarningEvaluator(new TestPhotoStorage(), new SkiaPhotoQualityAnalyzer());
        var job = CreateJob(originalWidth: 600, originalHeight: 700, storagePath: image.Path);

        var warnings = evaluatorWithAnalysis.Evaluate(job);

        Assert.Contains(warnings, warning => warning.Code == PhotoQualityWarningEvaluator.ImageMayBeBlurry);
    }

    private static PhotoJob CreateJob(
        int originalWidth,
        int originalHeight,
        int? cropX = null,
        int? cropY = null,
        int? cropWidth = null,
        int? cropHeight = null,
        DateTimeOffset? cropUpdatedAt = null,
        DateTimeOffset? digitalCreatedAt = null,
        DateTimeOffset? printSheetCreatedAt = null,
        string storagePath = "",
        int? outputCropX = null,
        int? outputCropY = null,
        int? outputCropWidth = null,
        int? outputCropHeight = null)
    {
        var job = new PhotoJob
        {
            OriginalFile = new PhotoFile
            {
                PixelWidth = originalWidth,
                PixelHeight = originalHeight,
                StoragePath = storagePath
            },
            CropX = cropX,
            CropY = cropY,
            CropWidth = cropWidth,
            CropHeight = cropHeight,
            CropUpdatedAtUtc = cropUpdatedAt
        };

        if (digitalCreatedAt is not null)
        {
            job.DigitalOutputFile = new PhotoFile
            {
                CreatedAtUtc = digitalCreatedAt.Value,
                SourceCropX = outputCropX,
                SourceCropY = outputCropY,
                SourceCropWidth = outputCropWidth,
                SourceCropHeight = outputCropHeight
            };
        }

        if (printSheetCreatedAt is not null)
        {
            job.PrintSheetFile = new PhotoFile
            {
                CreatedAtUtc = printSheetCreatedAt.Value,
                SourceCropX = outputCropX,
                SourceCropY = outputCropY,
                SourceCropWidth = outputCropWidth,
                SourceCropHeight = outputCropHeight
            };
        }

        return job;
    }

    private sealed class TestPhotoStorage : IPhotoStorage
    {
        public Task<StoredPhotoFile> SaveAsync(
            Guid publicId,
            DateTimeOffset createdAtUtc,
            string folder,
            string fileName,
            Stream content,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public FileStream OpenRead(string relativePath)
        {
            return File.OpenRead(relativePath);
        }
    }

    private sealed class TestImageFile : IDisposable
    {
        private TestImageFile(string path)
        {
            Path = path;
        }

        public string Path { get; }

        public static TestImageFile CreateSolid(int width, int height, SKColor color)
        {
            return Create(width, height, canvas => canvas.Clear(color));
        }

        public static TestImageFile CreateHorizontalGradient(int width, int height)
        {
            return Create(width, height, canvas =>
            {
                using var paint = new SKPaint();
                for (var x = 0; x < width; x++)
                {
                    var value = (byte)Math.Round(x * 255d / (width - 1));
                    paint.Color = new SKColor(value, value, value);
                    canvas.DrawLine(x, 0, x, height, paint);
                }
            });
        }

        public static TestImageFile CreateSplitBrightness(int width, int height)
        {
            return Create(width, height, canvas =>
            {
                canvas.Clear(new SKColor(245, 245, 245));
                using var paint = new SKPaint
                {
                    Color = new SKColor(35, 35, 35)
                };
                canvas.DrawRect(new SKRect(0, 0, width / 2f, height), paint);
            });
        }

        public void Dispose()
        {
            File.Delete(Path);
        }

        private static TestImageFile Create(int width, int height, Action<SKCanvas> draw)
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid():N}.jpg");
            using var bitmap = new SKBitmap(width, height);
            using (var canvas = new SKCanvas(bitmap))
            {
                draw(canvas);
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
            using var output = File.Create(path);
            data.SaveTo(output);

            return new TestImageFile(path);
        }
    }
}
