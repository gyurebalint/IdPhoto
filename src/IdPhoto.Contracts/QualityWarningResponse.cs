namespace IdPhoto.Contracts;

public sealed record QualityWarningResponse(
    string Code,
    QualityWarningSeverityDto Severity,
    string Message,
    QualityWarningAreaDto Area);
