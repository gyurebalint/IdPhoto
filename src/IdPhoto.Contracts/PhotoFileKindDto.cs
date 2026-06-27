using System.Text.Json.Serialization;

namespace IdPhoto.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PhotoFileKindDto
{
    Original = 1,
    Preview = 2,
    DigitalOutput = 3,
    PrintSheet = 4
}
