using IdPhoto.Api.Domain;
using IdPhoto.Contracts;

namespace IdPhoto.Api.Quality;

public interface IPhotoQualityWarningEvaluator
{
    IReadOnlyList<QualityWarningResponse> Evaluate(PhotoJob job);
}
