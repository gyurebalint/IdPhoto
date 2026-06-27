using System.Text.Json.Serialization;

namespace IdPhoto.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PhotoJobStatusDto
{
    Uploaded = 1,
    CropSelected = 2,
    Processing = 3,
    PreviewReady = 4,
    Failed = 5
}
