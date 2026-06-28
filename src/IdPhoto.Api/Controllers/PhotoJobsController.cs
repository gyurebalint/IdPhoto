using IdPhoto.Api.Data;
using IdPhoto.Api.Domain;
using IdPhoto.Api.Quality;
using IdPhoto.Api.Storage;
using IdPhoto.Contracts;
using IdPhoto.Processing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdPhoto.Api.Controllers;

[ApiController]
[Route("api/photo-jobs")]
public sealed class PhotoJobsController(
    IdPhotoDbContext dbContext,
    IPhotoStorage storage,
    IPhotoPreviewGenerator previewGenerator,
    IPhotoQualityWarningEvaluator warningEvaluator,
    ILogger<PhotoJobsController> logger) : ControllerBase
{
    private const int MaxUploadBytes = 12 * 1024 * 1024;
    private static readonly HashSet<string> SupportedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<ActionResult<CreatePhotoJobResponse>> Create([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest("No image file was received. Please choose a JPEG, PNG, or WebP image.");
        }

        if (file.Length > MaxUploadBytes)
        {
            return BadRequest($"Upload must be up to 12 MB. Received {file.Length} bytes for '{file.FileName}'.");
        }

        if (!SupportedContentTypes.Contains(file.ContentType))
        {
            return BadRequest("Supported image formats are JPEG, PNG, and WebP.");
        }

        await using var uploadBuffer = new MemoryStream();
        await file.CopyToAsync(uploadBuffer, cancellationToken);
        var uploadBytes = uploadBuffer.ToArray();

        if (uploadBytes.Length is <= 0 or > MaxUploadBytes)
        {
            return BadRequest($"Upload must be a non-empty image up to 12 MB. Read {uploadBytes.Length} bytes for '{file.FileName}'.");
        }

        ImageMetadata metadata;
        try
        {
            using var inspectionStream = new MemoryStream(uploadBytes);
            metadata = previewGenerator.Inspect(inspectionStream);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            return BadRequest("The uploaded file could not be decoded as an image.");
        }

        if (metadata.Width < 350 || metadata.Height < 450)
        {
            return BadRequest("The image must be at least 350 x 450 pixels.");
        }

        var now = DateTimeOffset.UtcNow;
        var job = new PhotoJob
        {
            PublicId = Guid.NewGuid(),
            Status = PhotoJobStatus.Uploaded,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.PhotoJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo job record created. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
            job.Id,
            job.PublicId,
            job.Status);

        var extension = ContentTypeToExtension(file.ContentType);
        await using var storageStream = new MemoryStream(uploadBytes);
        var storedFile = await storage.SaveAsync(
            job.PublicId,
            now,
            "original",
            $"original{extension}",
            storageStream,
            cancellationToken);

        var original = new PhotoFile
        {
            PhotoJobId = job.Id,
            Kind = PhotoFileKind.Original,
            StoragePath = storedFile.RelativePath,
            ContentType = file.ContentType,
            FileName = string.IsNullOrWhiteSpace(file.FileName) ? $"original{extension}" : Path.GetFileName(file.FileName),
            ByteSize = storedFile.ByteSize,
            PixelWidth = metadata.Width,
            PixelHeight = metadata.Height,
            Sha256 = storedFile.Sha256,
            CreatedAtUtc = now
        };

        dbContext.PhotoFiles.Add(original);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo file record created. PhotoJobId={PhotoJobId} PhotoFileId={PhotoFileId} PublicId={PublicId} Kind={Kind} StoragePath={StoragePath} ByteSize={ByteSize} PixelWidth={PixelWidth} PixelHeight={PixelHeight}",
            job.Id,
            original.Id,
            job.PublicId,
            original.Kind,
            original.StoragePath,
            original.ByteSize,
            original.PixelWidth,
            original.PixelHeight);

        job.OriginalFileId = original.Id;
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo job original file linked. PhotoJobId={PhotoJobId} PublicId={PublicId} OriginalFileId={OriginalFileId}",
            job.Id,
            job.PublicId,
            job.OriginalFileId);
        await transaction.CommitAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { publicId = job.PublicId }, new CreatePhotoJobResponse(
            job.Id,
            job.PublicId,
            ToStatusDto(job.Status),
            ToFileResponse(original)));
    }

    [HttpGet("{publicId:guid}")]
    public async Task<ActionResult<PhotoJobResponse>> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        return job is null ? NotFound() : ToJobResponse(job);
    }

    [HttpPut("{publicId:guid}/crop")]
    public async Task<ActionResult<PhotoJobResponse>> SaveCrop(
        Guid publicId,
        CropRequest request,
        CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        if (job?.OriginalFile is null)
        {
            return NotFound();
        }

        var crop = new CropRectangle(request.X, request.Y, request.Width, request.Height);
        var metadata = new ImageMetadata(job.OriginalFile.PixelWidth, job.OriginalFile.PixelHeight);
        var cropRatio = HungarianIdPhotoSettings.Default.CropRatio;

        if (!crop.IsValidFor(metadata))
        {
            return BadRequest("Crop rectangle is outside the original image bounds.");
        }

        if (!crop.HasAspectRatio(cropRatio.Width, cropRatio.Height))
        {
            return BadRequest("Crop rectangle must use the 35:45 aspect ratio.");
        }

        var cropChanged =
            job.CropX != crop.X ||
            job.CropY != crop.Y ||
            job.CropWidth != crop.Width ||
            job.CropHeight != crop.Height;
        var statusChanged = job.Status != PhotoJobStatus.CropSelected || job.FailureReason is not null;

        job.CropX = crop.X;
        job.CropY = crop.Y;
        job.CropWidth = crop.Width;
        job.CropHeight = crop.Height;
        job.Status = PhotoJobStatus.CropSelected;
        job.FailureReason = null;

        if (cropChanged)
        {
            job.CropUpdatedAtUtc = DateTimeOffset.UtcNow;
            job.UpdatedAtUtc = job.CropUpdatedAtUtc.Value;
        }
        else if (statusChanged)
        {
            job.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo crop saved. PhotoJobId={PhotoJobId} PublicId={PublicId} CropX={CropX} CropY={CropY} CropWidth={CropWidth} CropHeight={CropHeight} Status={Status}",
            job.Id,
            job.PublicId,
            job.CropX,
            job.CropY,
            job.CropWidth,
            job.CropHeight,
            job.Status);

        return ToJobResponse(job);
    }

    [HttpPost("{publicId:guid}/preview")]
    public async Task<ActionResult<PhotoJobResponse>> GeneratePreview(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        if (job?.OriginalFile is null)
        {
            return NotFound();
        }

        if (job.CropX is null || job.CropY is null || job.CropWidth is null || job.CropHeight is null)
        {
            return BadRequest("A crop rectangle must be selected before generating a preview.");
        }

        var now = DateTimeOffset.UtcNow;
        job.Status = PhotoJobStatus.Processing;
        job.UpdatedAtUtc = now;
        job.FailureReason = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo job status saved. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
            job.Id,
            job.PublicId,
            job.Status);

        try
        {
            await using var originalStream = storage.OpenRead(job.OriginalFile.StoragePath);
            var preview = previewGenerator.GeneratePreview(
                originalStream,
                new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value),
                HungarianIdPhotoSettings.Default.Preview);

            await using var previewStream = new MemoryStream(preview.Bytes);
            var storedPreview = await storage.SaveAsync(
                job.PublicId,
                job.CreatedAtUtc,
                "preview",
                "preview.jpg",
                previewStream,
                cancellationToken);

            var previewFile = job.PreviewFile ?? new PhotoFile
            {
                PhotoJobId = job.Id,
                Kind = PhotoFileKind.Preview
            };
            SetFileMetadata(
                previewFile,
                storedPreview.RelativePath,
                preview.ContentType,
                "preview.jpg",
                storedPreview.ByteSize,
                preview.Width,
                preview.Height,
                storedPreview.Sha256,
                new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value));

            if (previewFile.Id == 0)
            {
                dbContext.PhotoFiles.Add(previewFile);
            }

            job.PreviewFile = previewFile;
            job.Status = PhotoJobStatus.PreviewReady;
            job.CompletedAtUtc = DateTimeOffset.UtcNow;
            job.UpdatedAtUtc = job.CompletedAtUtc.Value;

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Photo preview saved. PhotoJobId={PhotoJobId} PhotoFileId={PhotoFileId} PublicId={PublicId} Kind={Kind} StoragePath={StoragePath} ByteSize={ByteSize} PixelWidth={PixelWidth} PixelHeight={PixelHeight} Status={Status}",
                job.Id,
                previewFile.Id,
                job.PublicId,
                previewFile.Kind,
                previewFile.StoragePath,
                previewFile.ByteSize,
                previewFile.PixelWidth,
                previewFile.PixelHeight,
                job.Status);

            return ToJobResponse(job);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or ArgumentOutOfRangeException)
        {
            job.Status = PhotoJobStatus.Failed;
            job.FailureReason = exception.Message;
            job.UpdatedAtUtc = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                exception,
                "Photo preview failed and job failure state was saved. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
                job.Id,
                job.PublicId,
                job.Status);

            return BadRequest(exception.Message);
        }
    }

    [HttpPost("{publicId:guid}/digital")]
    public async Task<ActionResult<PhotoJobResponse>> GenerateDigitalOutput(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        if (job?.OriginalFile is null)
        {
            return NotFound();
        }

        if (job.CropX is null || job.CropY is null || job.CropWidth is null || job.CropHeight is null)
        {
            return BadRequest("A crop rectangle must be selected before generating a digital output.");
        }

        var previousStatus = job.Status;
        var now = DateTimeOffset.UtcNow;
        job.Status = PhotoJobStatus.Processing;
        job.UpdatedAtUtc = now;
        job.FailureReason = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo job status saved. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
            job.Id,
            job.PublicId,
            job.Status);

        try
        {
            await using var originalStream = storage.OpenRead(job.OriginalFile.StoragePath);
            var digital = previewGenerator.GenerateDigitalOutput(
                originalStream,
                new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value),
                HungarianIdPhotoSettings.Default.Digital);

            await using var digitalStream = new MemoryStream(digital.Bytes);
            var storedDigital = await storage.SaveAsync(
                job.PublicId,
                job.CreatedAtUtc,
                "digital",
                "digital.jpg",
                digitalStream,
                cancellationToken);

            var digitalFile = job.DigitalOutputFile ?? new PhotoFile
            {
                PhotoJobId = job.Id,
                Kind = PhotoFileKind.DigitalOutput
            };
            SetFileMetadata(
                digitalFile,
                storedDigital.RelativePath,
                digital.ContentType,
                "digital.jpg",
                storedDigital.ByteSize,
                digital.Width,
                digital.Height,
                storedDigital.Sha256,
                new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value));

            if (digitalFile.Id == 0)
            {
                dbContext.PhotoFiles.Add(digitalFile);
            }

            job.DigitalOutputFile = digitalFile;
            job.Status = job.PreviewFile is not null
                ? PhotoJobStatus.PreviewReady
                : previousStatus is PhotoJobStatus.Uploaded or PhotoJobStatus.Failed or PhotoJobStatus.Processing
                    ? PhotoJobStatus.CropSelected
                    : previousStatus;
            job.CompletedAtUtc = DateTimeOffset.UtcNow;
            job.UpdatedAtUtc = job.CompletedAtUtc.Value;

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Photo digital output saved. PhotoJobId={PhotoJobId} PhotoFileId={PhotoFileId} PublicId={PublicId} Kind={Kind} StoragePath={StoragePath} ByteSize={ByteSize} PixelWidth={PixelWidth} PixelHeight={PixelHeight} Status={Status}",
                job.Id,
                digitalFile.Id,
                job.PublicId,
                digitalFile.Kind,
                digitalFile.StoragePath,
                digitalFile.ByteSize,
                digitalFile.PixelWidth,
                digitalFile.PixelHeight,
                job.Status);

            return ToJobResponse(job);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or ArgumentOutOfRangeException)
        {
            job.Status = PhotoJobStatus.Failed;
            job.FailureReason = exception.Message;
            job.UpdatedAtUtc = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                exception,
                "Photo digital output failed and job failure state was saved. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
                job.Id,
                job.PublicId,
                job.Status);

            return BadRequest(exception.Message);
        }
    }

    [HttpPost("{publicId:guid}/print-sheet")]
    public async Task<ActionResult<PhotoJobResponse>> GeneratePrintSheet(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        if (job?.OriginalFile is null)
        {
            return NotFound();
        }

        if (job.CropX is null || job.CropY is null || job.CropWidth is null || job.CropHeight is null)
        {
            return BadRequest("A crop rectangle must be selected before generating a print sheet.");
        }

        var previousStatus = job.Status;
        var now = DateTimeOffset.UtcNow;
        job.Status = PhotoJobStatus.Processing;
        job.UpdatedAtUtc = now;
        job.FailureReason = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Photo job status saved. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
            job.Id,
            job.PublicId,
            job.Status);

        try
        {
            await using var originalStream = storage.OpenRead(job.OriginalFile.StoragePath);
            var printSheet = previewGenerator.GeneratePrintSheet(
                originalStream,
                new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value),
                HungarianIdPhotoSettings.Default.Digital,
                HungarianIdPhotoSettings.Default.PrintSheet);

            await using var printSheetStream = new MemoryStream(printSheet.Bytes);
            var storedPrintSheet = await storage.SaveAsync(
                job.PublicId,
                job.CreatedAtUtc,
                "print-sheet",
                "print-sheet.jpg",
                printSheetStream,
                cancellationToken);

            var printSheetFile = job.PrintSheetFile ?? new PhotoFile
            {
                PhotoJobId = job.Id,
                Kind = PhotoFileKind.PrintSheet
            };
            SetFileMetadata(
                printSheetFile,
                storedPrintSheet.RelativePath,
                printSheet.ContentType,
                "print-sheet.jpg",
                storedPrintSheet.ByteSize,
                printSheet.Width,
                printSheet.Height,
                storedPrintSheet.Sha256,
                new CropRectangle(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value));

            if (printSheetFile.Id == 0)
            {
                dbContext.PhotoFiles.Add(printSheetFile);
            }

            job.PrintSheetFile = printSheetFile;
            job.Status = job.PreviewFile is not null
                ? PhotoJobStatus.PreviewReady
                : previousStatus is PhotoJobStatus.Uploaded or PhotoJobStatus.Failed or PhotoJobStatus.Processing
                    ? PhotoJobStatus.CropSelected
                    : previousStatus;
            job.CompletedAtUtc = DateTimeOffset.UtcNow;
            job.UpdatedAtUtc = job.CompletedAtUtc.Value;

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Photo print sheet saved. PhotoJobId={PhotoJobId} PhotoFileId={PhotoFileId} PublicId={PublicId} Kind={Kind} StoragePath={StoragePath} ByteSize={ByteSize} PixelWidth={PixelWidth} PixelHeight={PixelHeight} Status={Status}",
                job.Id,
                printSheetFile.Id,
                job.PublicId,
                printSheetFile.Kind,
                printSheetFile.StoragePath,
                printSheetFile.ByteSize,
                printSheetFile.PixelWidth,
                printSheetFile.PixelHeight,
                job.Status);

            return ToJobResponse(job);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or ArgumentOutOfRangeException)
        {
            job.Status = PhotoJobStatus.Failed;
            job.FailureReason = exception.Message;
            job.UpdatedAtUtc = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                exception,
                "Photo print sheet failed and job failure state was saved. PhotoJobId={PhotoJobId} PublicId={PublicId} Status={Status}",
                job.Id,
                job.PublicId,
                job.Status);

            return BadRequest(exception.Message);
        }
    }

    [HttpGet("{publicId:guid}/files/original")]
    public async Task<IActionResult> GetOriginalFile(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        return job?.OriginalFile is null
            ? NotFound()
            : File(storage.OpenRead(job.OriginalFile.StoragePath), job.OriginalFile.ContentType);
    }

    [HttpGet("{publicId:guid}/files/preview")]
    public async Task<IActionResult> GetPreviewFile(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        return job?.PreviewFile is null
            ? NotFound()
            : File(storage.OpenRead(job.PreviewFile.StoragePath), job.PreviewFile.ContentType);
    }

    [HttpGet("{publicId:guid}/files/digital")]
    public async Task<IActionResult> GetDigitalFile(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        return job?.DigitalOutputFile is null
            ? NotFound()
            : File(
                storage.OpenRead(job.DigitalOutputFile.StoragePath),
                job.DigitalOutputFile.ContentType,
                "hungarian-id-digital.jpg");
    }

    [HttpGet("{publicId:guid}/files/print-sheet")]
    public async Task<IActionResult> GetPrintSheetFile(Guid publicId, CancellationToken cancellationToken)
    {
        var job = await LoadJob(publicId, cancellationToken);

        return job?.PrintSheetFile is null
            ? NotFound()
            : File(
                storage.OpenRead(job.PrintSheetFile.StoragePath),
                job.PrintSheetFile.ContentType,
                "hungarian-id-print-sheet-10x15.jpg");
    }

    private async Task<PhotoJob?> LoadJob(Guid publicId, CancellationToken cancellationToken)
    {
        return await dbContext.PhotoJobs
            .Include(job => job.OriginalFile)
            .Include(job => job.PreviewFile)
            .Include(job => job.DigitalOutputFile)
            .Include(job => job.PrintSheetFile)
            .FirstOrDefaultAsync(job => job.PublicId == publicId, cancellationToken);
    }

    private PhotoJobResponse ToJobResponse(PhotoJob job)
    {
        var crop = job.CropX is null || job.CropY is null || job.CropWidth is null || job.CropHeight is null
            ? null
            : new CropResponse(job.CropX.Value, job.CropY.Value, job.CropWidth.Value, job.CropHeight.Value);

        return new PhotoJobResponse(
            job.Id,
            job.PublicId,
            ToStatusDto(job.Status),
            job.TargetDocumentType,
            job.OutputWidthRatio,
            job.OutputHeightRatio,
            crop,
            job.OriginalFile is null ? null : ToFileResponse(job.OriginalFile),
            job.PreviewFile is null ? null : ToFileResponse(job.PreviewFile),
            job.DigitalOutputFile is null ? null : ToFileResponse(job.DigitalOutputFile),
            job.PrintSheetFile is null ? null : ToFileResponse(job.PrintSheetFile),
            job.DigitalOutputFile is not null,
            job.PrintSheetFile is not null,
            job.CreatedAtUtc,
            job.UpdatedAtUtc,
            job.FailureReason)
        {
            Warnings = warningEvaluator.Evaluate(job)
        };
    }

    private static PhotoFileResponse ToFileResponse(PhotoFile file)
    {
        return new PhotoFileResponse(
            file.Id,
            ToFileKindDto(file.Kind),
            file.ContentType,
            file.FileName,
            file.ByteSize,
            file.PixelWidth,
            file.PixelHeight);
    }

    private static void SetFileMetadata(
        PhotoFile file,
        string storagePath,
        string contentType,
        string fileName,
        long byteSize,
        int pixelWidth,
        int pixelHeight,
        string sha256,
        CropRectangle? sourceCrop = null)
    {
        file.StoragePath = storagePath;
        file.ContentType = contentType;
        file.FileName = fileName;
        file.ByteSize = byteSize;
        file.PixelWidth = pixelWidth;
        file.PixelHeight = pixelHeight;
        file.SourceCropX = sourceCrop?.X;
        file.SourceCropY = sourceCrop?.Y;
        file.SourceCropWidth = sourceCrop?.Width;
        file.SourceCropHeight = sourceCrop?.Height;
        file.Sha256 = sha256;
        file.CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static PhotoJobStatusDto ToStatusDto(PhotoJobStatus status)
    {
        return status switch
        {
            PhotoJobStatus.Uploaded => PhotoJobStatusDto.Uploaded,
            PhotoJobStatus.CropSelected => PhotoJobStatusDto.CropSelected,
            PhotoJobStatus.Processing => PhotoJobStatusDto.Processing,
            PhotoJobStatus.PreviewReady => PhotoJobStatusDto.PreviewReady,
            PhotoJobStatus.Failed => PhotoJobStatusDto.Failed,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown photo job status.")
        };
    }

    private static PhotoFileKindDto ToFileKindDto(PhotoFileKind kind)
    {
        return kind switch
        {
            PhotoFileKind.Original => PhotoFileKindDto.Original,
            PhotoFileKind.Preview => PhotoFileKindDto.Preview,
            PhotoFileKind.DigitalOutput => PhotoFileKindDto.DigitalOutput,
            PhotoFileKind.PrintSheet => PhotoFileKindDto.PrintSheet,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown photo file kind.")
        };
    }

    private static string ContentTypeToExtension(string contentType)
    {
        return contentType.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => ".jpg"
        };
    }
}
