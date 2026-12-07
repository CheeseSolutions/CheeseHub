namespace CheeseSolutions.Build.Doctor;

/// <summary>The hub files embedded in the tool (see the csproj): managed files, community templates, Sdk.props.</summary>
internal static class Templates
{
    public static string Read(string name)
    {
        using var stream = typeof(Templates).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded hub file '{name}' is missing.");
        using var reader = new StreamReader(stream);
        return Normalize(reader.ReadToEnd());
    }

    /// <summary>LF line endings, so a CRLF checkout compares equal (the content is what matters).</summary>
    public static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);
}
