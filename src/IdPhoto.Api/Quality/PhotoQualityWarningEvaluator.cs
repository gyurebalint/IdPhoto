using IdPhoto.Api.Domain;
using IdPhoto.Api.Storage;
using IdPhoto.Contracts;
using IdPhoto.Processing;

namespace IdPhoto.Api.Quality;

public sealed class PhotoQualityWarningEvaluator : IPhotoQualityWarningEvaluator
{
    public const string OriginalResolutionLow = "original_resolution_low";
    public const string CropPrintResolutionLow = "crop_print_resolution_low";
    public const string CropDigitalUpscale = "crop_digital_upscale";
    public const string CropNearEdge = "crop_near_edge";
    public const string ImageTooDark = "image_too_dark";
    public const string ImageTooBright = "image_too_bright";
    public const string ImageLowContrast = "image_low_contrast";
    public const string ImageMayBeBlurry = "image_may_be_blurry";
    public const string DigitalOutputStale = "digital_output_stale";
    public const string PrintSheetStale = "print_sheet_stale";

    private const double EdgeMarginRatio = 0.03;
    private const double DarkBrightnessThreshold = 55;
    private const double BrightBrightnessThreshold = 225;
    private const double LowContrastThreshold = 22;
    private const double SharpnessContrastFloor = 28;
    private const double LowSharpnessThreshold = 18;

    private readonly HungarianIdPhotoSettings settings;
    private readonly IPhotoStorage? storage;
    private readonly IPhotoQualityAnalyzer? qualityAnalyzer;

    public PhotoQualityWarningEvaluator()
        : this(HungarianIdPhotoSettings.Default)
    {
    }

    public PhotoQualityWarningEvaluator(
        IPhotoStorage storage,
        IPhotoQualityAnalyzer qualityAnalyzer)
        : this(HungarianIdPhotoSettings.Default, storage, qualityAnalyzer)
    {
    }

    public PhotoQualityWarningEvaluator(HungarianIdPhotoSettings settings)
        : this(settings, null, null)
    {
    }

    private PhotoQualityWarningEvaluator(
        HungarianIdPhotoSettings settings,
        IPhotoStorage? storage,
        IPhotoQualityAnalyzer? qualityAnalyzer)
    {
        this.settings = settings;
        this.storage = storage;
        this.qualityAnalyzer = qualityAnalyzer;
    }

    public IReadOnlyList<QualityWarningResponse> Evaluate(PhotoJob job)
    {
        var warnings = new List<QualityWarningResponse>();

        AddOriginalResolutionWarning(job, warnings);
        AddCropWarnings(job, warnings);
        AddImageAnalysisWarnings(job, warnings);
        AddStaleOutputWarnings(job, warnings);

        return warnings;
    }

    private void AddOriginalResolutionWarning(PhotoJob job, List<QualityWarningResponse> warnings)
    {
        if (job.OriginalFile is null)
        {
            return;
        }

        if (job.OriginalFile.PixelWidth >= settings.PrintSheet.PhotoWidth &&
            job.OriginalFile.PixelHeight >= settings.PrintSheet.PhotoHeight)
        {
            return;
        }

        warnings.Add(new QualityWarningResponse(
            OriginalResolutionLow,
            QualityWarningSeverityDto.Warning,
            $"Original image is {job.OriginalFile.PixelWidth} x {job.OriginalFile.PixelHeight} px, below the {settings.PrintSheet.PhotoWidth} x {settings.PrintSheet.PhotoHeight} px 300 DPI print target.",
            QualityWarningAreaDto.OriginalImage));
    }

    private void AddCropWarnings(PhotoJob job, List<QualityWarningResponse> warnings)
    {
        if (job.OriginalFile is null ||
            job.CropX is null ||
            job.CropY is null ||
            job.CropWidth is null ||
            job.CropHeight is null)
        {
            return;
        }

        if (job.CropWidth.Value < settings.PrintSheet.PhotoWidth ||
            job.CropHeight.Value < settings.PrintSheet.PhotoHeight)
        {
            warnings.Add(new QualityWarningResponse(
                CropPrintResolutionLow,
                QualityWarningSeverityDto.Warning,
                $"Selected crop is {job.CropWidth} x {job.CropHeight} px, below the {settings.PrintSheet.PhotoWidth} x {settings.PrintSheet.PhotoHeight} px 300 DPI print target.",
                QualityWarningAreaDto.Crop));
        }
        else if (job.CropWidth.Value < settings.Digital.Width ||
            job.CropHeight.Value < settings.Digital.Height)
        {
            warnings.Add(new QualityWarningResponse(
                CropDigitalUpscale,
                QualityWarningSeverityDto.Info,
                $"Selected crop is {job.CropWidth} x {job.CropHeight} px. This is enough for 300 DPI print, but the high-resolution digital JPG may look slightly softer.",
                QualityWarningAreaDto.Crop));
        }

        var edgeMarginX = Math.Ceiling(job.OriginalFile.PixelWidth * EdgeMarginRatio);
        var edgeMarginY = Math.Ceiling(job.OriginalFile.PixelHeight * EdgeMarginRatio);
        var rightMargin = job.OriginalFile.PixelWidth - (job.CropX.Value + job.CropWidth.Value);
        var bottomMargin = job.OriginalFile.PixelHeight - (job.CropY.Value + job.CropHeight.Value);

        if (job.CropX.Value <= edgeMarginX ||
            job.CropY.Value <= edgeMarginY ||
            rightMargin <= edgeMarginX ||
            bottomMargin <= edgeMarginY)
        {
            warnings.Add(new QualityWarningResponse(
                CropNearEdge,
                QualityWarningSeverityDto.Info,
                "Selected crop is very close to the edge of the source photo. Leave some room around the head and shoulders if possible.",
                QualityWarningAreaDto.Crop));
        }
    }

    private void AddImageAnalysisWarnings(PhotoJob job, List<QualityWarningResponse> warnings)
    {
        if (job.OriginalFile is null || storage is null || qualityAnalyzer is null)
        {
            return;
        }

        ImageQualityAnalysis analysis;
        try
        {
            using var stream = storage.OpenRead(job.OriginalFile.StoragePath);
            analysis = qualityAnalyzer.Analyze(stream, GetCurrentCrop(job));
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or ArgumentException)
        {
            return;
        }

        if (analysis.AverageBrightness < DarkBrightnessThreshold)
        {
            warnings.Add(new QualityWarningResponse(
                ImageTooDark,
                QualityWarningSeverityDto.Warning,
                "Image looks very dark. Use brighter, even lighting if possible.",
                QualityWarningAreaDto.Lighting));
        }
        else if (analysis.AverageBrightness > BrightBrightnessThreshold)
        {
            warnings.Add(new QualityWarningResponse(
                ImageTooBright,
                QualityWarningSeverityDto.Warning,
                "Image looks very bright. Avoid overexposed lighting if possible.",
                QualityWarningAreaDto.Lighting));
        }

        if (analysis.Contrast < LowContrastThreshold)
        {
            warnings.Add(new QualityWarningResponse(
                ImageLowContrast,
                QualityWarningSeverityDto.Info,
                "Image has low contrast. Make sure the face is clearly separated from the background.",
                QualityWarningAreaDto.Lighting));
        }
        else if (analysis.Contrast >= SharpnessContrastFloor &&
            analysis.Sharpness < LowSharpnessThreshold)
        {
            warnings.Add(new QualityWarningResponse(
                ImageMayBeBlurry,
                QualityWarningSeverityDto.Info,
                "Image may be blurry. Check the eyes and facial details before using the result.",
                QualityWarningAreaDto.Sharpness));
        }
    }

    private static void AddStaleOutputWarnings(PhotoJob job, List<QualityWarningResponse> warnings)
    {
        var currentCrop = GetCurrentCrop(job);
        if (currentCrop is null)
        {
            return;
        }

        if (job.DigitalOutputFile is not null &&
            HasDifferentSourceCrop(job.DigitalOutputFile, currentCrop))
        {
            warnings.Add(new QualityWarningResponse(
                DigitalOutputStale,
                QualityWarningSeverityDto.Warning,
                "Digital JPG was generated before the latest crop change. Download again to refresh it.",
                QualityWarningAreaDto.Output));
        }

        if (job.PrintSheetFile is not null &&
            HasDifferentSourceCrop(job.PrintSheetFile, currentCrop))
        {
            warnings.Add(new QualityWarningResponse(
                PrintSheetStale,
                QualityWarningSeverityDto.Warning,
                "10x15 print sheet was generated before the latest crop change. Download again to refresh it.",
                QualityWarningAreaDto.Output));
        }
    }

    private static CropRectangle? GetCurrentCrop(PhotoJob job)
    {
        return job.CropX is null || job.CropY is null || job.CropWidth is null || job.CropHeight is null
            ? null
            : new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value);
    }

    private static bool HasDifferentSourceCrop(PhotoFile file, CropRectangle currentCrop)
    {
        if (file.SourceCropX is null ||
            file.SourceCropY is null ||
            file.SourceCropWidth is null ||
            file.SourceCropHeight is null)
        {
            return false;
        }

        return file.SourceCropX != currentCrop.X ||
            file.SourceCropY != currentCrop.Y ||
            file.SourceCropWidth != currentCrop.Width ||
            file.SourceCropHeight != currentCrop.Height;
    }
}
