using EnglishBridge.Models.Content;
using Microsoft.AspNetCore.Identity;

namespace EnglishBridge.Entities.Data;

/// <summary>Compte d'un apprenant (et, avec le rôle Admin, d'un administrateur). Géré par ASP.NET Core Identity.</summary>
public sealed class User : IdentityUser<Guid>
{
    public User()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    public required string DisplayName { get; set; }

    public CefrLevel StartingLevel { get; set; } = CefrLevel.A1;

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? LastLoginAt { get; set; }

    public bool IsDisabled { get; set; }

    /// <summary>Vrai après une réinitialisation par un admin : un nouveau mot de passe est exigé.</summary>
    public bool MustChangePassword { get; set; }
}
