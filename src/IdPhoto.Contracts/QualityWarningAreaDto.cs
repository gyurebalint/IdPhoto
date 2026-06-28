using System.Text.Json.Serialization;

namespace IdPhoto.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QualityWarningAreaDto
{
    OriginalImage = 1,
    Crop = 2,
    Output = 3,
    Lighting = 4,
    Sharpness = 5,
    JobState = 6
}
