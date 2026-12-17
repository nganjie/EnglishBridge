using Microsoft.AspNetCore.Identity;

namespace EnglishBridge.Entities.Data;

/// <summary>Rôle d'un compte : <see cref="Learner"/> pour tous, <see cref="Admin"/> en plus pour les administrateurs.</summary>
public sealed class Role : IdentityRole<Guid>
{
    public const string Learner = "Learner";
    public const string Admin = "Admin";

    /// <summary>Identifiants fixes : les deux rôles sont créés par la migration.</summary>
    public static readonly Guid LearnerId = Guid.Parse("0193f1a0-0000-7000-8000-00000000a001");
    public static readonly Guid AdminId = Guid.Parse("0193f1a0-0000-7000-8000-00000000a002");
}
