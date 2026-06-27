using IdPhoto.Processing;

namespace IdPhoto.Tests;

public sealed class CropRectangleTests
{
    [Fact]
    public void IsValidFor_ReturnsTrue_WhenCropIsInsideImageBounds()
    {
        var image = new ImageMetadata(1000, 1400);
        var crop = new CropRectangle(150, 50, 700, 900);

        Assert.True(crop.IsValidFor(image));
    }

    [Fact]
    public void IsValidFor_ReturnsFalse_WhenCropExceedsImageBounds()
    {
        var image = new ImageMetadata(1000, 1400);
        var crop = new CropRectangle(400, 600, 700, 900);

        Assert.False(crop.IsValidFor(image));
    }

    [Fact]
    public void HasAspectRatio_ReturnsTrue_ForHungarianIdRatio()
    {
        var crop = new CropRectangle(0, 0, 700, 900);

        Assert.True(crop.HasAspectRatio(35, 45));
    }

    [Fact]
    public void IsValidFor_ReturnsFalse_WhenCropHasNoArea()
    {
        var image = new ImageMetadata(1000, 1400);

        Assert.False(new CropRectangle(0, 0, 0, 900).IsValidFor(image));
        Assert.False(new CropRectangle(0, 0, 700, 0).IsValidFor(image));
    }

    [Fact]
    public void HasAspectRatio_ReturnsFalse_ForNonHungarianIdRatio()
    {
        var crop = new CropRectangle(0, 0, 900, 900);

        Assert.False(crop.HasAspectRatio(35, 45));
    }
}
