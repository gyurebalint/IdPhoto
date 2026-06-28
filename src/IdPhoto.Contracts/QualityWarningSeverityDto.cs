using System.Text.Json.Serialization;

namespace IdPhoto.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QualityWarningSeverityDto
{
    Info = 1,
    Warning = 2,
    Error = 3
}
