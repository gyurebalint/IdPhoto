namespace IdPhoto.Api.Domain;

public enum PhotoJobStatus
{
    Uploaded = 1,
    CropSelected = 2,
    Processing = 3,
    PreviewReady = 4,
    Failed = 5
}
