namespace IdPhoto.Processing;

public interface IPhotoQualityAnalyzer
{
    ImageQualityAnalysis Analyze(Stream imageStream, CropRectangle? crop = null);
}
