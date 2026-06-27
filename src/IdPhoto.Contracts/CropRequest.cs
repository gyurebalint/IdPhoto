namespace IdPhoto.Contracts;

public sealed record CropRequest(int X, int Y, int Width, int Height);
