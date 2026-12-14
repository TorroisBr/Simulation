namespace WorldAtlas.Desktop.City;

public sealed class CityViewerOpenException : Exception
{
    public CityViewerOpenException(string code, string jsonPointer, string message)
        : base(message)
    {
        Code = code;
        JsonPointer = jsonPointer;
    }

    public string Code { get; }
    public string JsonPointer { get; }
}
