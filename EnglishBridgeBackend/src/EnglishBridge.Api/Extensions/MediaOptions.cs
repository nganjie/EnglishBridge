namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Dossier des images envoyées (spec images-cours-exercices). Relatif au dossier de l'application s'il n'est pas absolu ;
/// en production, un volume Docker est monté sur <c>/app/media</c>.
/// </summary>
public sealed class MediaOptions
{
    public const string SectionName = "Media";

    public string Path { get; set; } = "media";
}
