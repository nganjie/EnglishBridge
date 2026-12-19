namespace EnglishBridge.Mcp.Services;

/// <summary>Texte de la charte éditoriale, embarqué dans l'assemblage (Guides/charte-editoriale.md).</summary>
public static class EditorialGuide
{
    public const string ResourceUri = "englishbridge://guides/charte-editoriale";

    private static readonly Lazy<string> Content = new(() =>
    {
        using var stream = typeof(EditorialGuide).Assembly.GetManifestResourceStream("EnglishBridge.Mcp.Guides.charte-editoriale.md")
            ?? throw new InvalidOperationException("La charte éditoriale n'est pas embarquée dans l'assemblage.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    public static string Text => Content.Value;
}
