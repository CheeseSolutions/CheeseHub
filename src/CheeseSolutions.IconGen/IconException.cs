namespace CheeseSolutions.IconGen;

/// <summary>An icon file that IconGen cannot use, with the reason.</summary>
internal sealed class IconException(string file, string message) : Exception(message)
{
    public string File { get; } = file;
}
