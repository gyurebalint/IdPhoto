namespace IdPhoto.Processing;

public sealed record CropRectangle(int X, int Y, int Width, int Height)
{
    public bool IsValidFor(ImageMetadata image)
    {
        return X >= 0
            && Y >= 0
            && Width > 0
            && Height > 0
            && X + Width <= image.Width
            && Y + Height <= image.Height;
    }

    public bool HasAspectRatio(int widthRatio, int heightRatio, double tolerance = 0.01)
    {
        var expected = (double)widthRatio / heightRatio;
        var actual = (double)Width / Height;

        return Math.Abs(expected - actual) <= tolerance;
    }
}
