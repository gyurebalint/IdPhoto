namespace IdPhoto.Processing;

public interface IPhotoPreviewGenerator
{
    ImageMetadata Inspect(Stream imageStream);

    PreviewImage GeneratePreview(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings settings);

    PreviewImage GenerateDigitalOutput(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings settings);

    PreviewImage GeneratePrintSheet(
        Stream originalImageStream,
        CropRectangle crop,
        ImageExportSettings digitalSettings,
        PrintSheetSettings printSheetSettings);
}
