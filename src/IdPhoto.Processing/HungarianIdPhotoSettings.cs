namespace IdPhoto.Processing;

public sealed record HungarianIdPhotoSettings(
    AspectRatioSettings CropRatio,
    ImageExportSettings Preview,
    ImageExportSettings Digital,
    PrintSheetSettings PrintSheet)
{
    public static HungarianIdPhotoSettings Default { get; } = new(
        CropRatio: new AspectRatioSettings(35, 45),
        Preview: new ImageExportSettings(700, 900, 90),
        Digital: new ImageExportSettings(827, 1063, 92),
        PrintSheet: new PrintSheetSettings(
            Width: 1181,
            Height: 1772,
            Dpi: 300,
            CopyCount: 4,
            PhotoWidth: 413,
            PhotoHeight: 531,
            JpegQuality: 92));
}
