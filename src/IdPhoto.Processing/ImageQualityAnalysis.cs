namespace IdPhoto.Processing;

public sealed record ImageQualityAnalysis(
    double AverageBrightness,
    double Contrast,
    double Sharpness);
