namespace EnglishBridge.Models.Content;

/// <summary>Codes d'erreur stables du contenu ; l'interface compose le texte affiché.</summary>
public static class ContentErrorCodes
{
    public const string Duplicate = "content.duplicate";
    public const string ExampleRequired = "content.example_required";
    public const string NotEmpty = "content.not_empty";
    public const string NameTaken = "content.name_taken";
    public const string NotFound = "content.not_found";
    public const string ParentNotFound = "content.parent_not_found";
    public const string InvalidOrder = "content.invalid_order";
    public const string ConcurrentUpdate = "content.concurrent_update";

    /// <summary>Le contenu est déjà dans le statut demandé (déjà validé, déjà rejeté).</summary>
    public const string InvalidStatus = "content.invalid_status";
    public const string ValidationInvalid = "validation.invalid";
    public const string ImportInvalid = "import.invalid";

    /// <summary>Seule la dernière écriture d'un contenu peut être annulée.</summary>
    public const string NotLatest = "audit.not_latest";
}

/// <summary>Codes d'un champ en erreur, dans <c>details</c> de <c>validation.invalid</c>.</summary>
public static class FieldErrorCodes
{
    public const string Required = "required";
    public const string TooLong = "too_long";
    public const string Invalid = "invalid";
}
