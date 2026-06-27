namespace IdPhoto.Processing;

public static class PrintSheetLayout
{
    public static IReadOnlyList<PixelRectangle> CalculateCopyRectangles(PrintSheetSettings settings)
    {
        if (settings.CopyCount != 4)
        {
            throw new ArgumentException("Milestone 1 print sheet layout supports exactly 4 copies.", nameof(settings));
        }

        var gap = Math.Min(settings.Width, settings.Height) / 20;
        var totalCopyWidth = settings.PhotoWidth * 2 + gap;
        var totalCopyHeight = settings.PhotoHeight * 2 + gap;
        var startX = (settings.Width - totalCopyWidth) / 2;
        var startY = (settings.Height - totalCopyHeight) / 2;

        return
        [
            new PixelRectangle(startX, startY, settings.PhotoWidth, settings.PhotoHeight),
            new PixelRectangle(startX + settings.PhotoWidth + gap, startY, settings.PhotoWidth, settings.PhotoHeight),
            new PixelRectangle(startX, startY + settings.PhotoHeight + gap, settings.PhotoWidth, settings.PhotoHeight),
            new PixelRectangle(startX + settings.PhotoWidth + gap, startY + settings.PhotoHeight + gap, settings.PhotoWidth, settings.PhotoHeight)
        ];
    }
}
