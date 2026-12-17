using EnglishBridge.Entities.Data;
using Microsoft.AspNetCore.Identity;

namespace EnglishBridge.Api.Services;

/// <summary>Refuse les 1 000 mots de passe les plus courants, sans tenir compte de la casse (spec comptes, C6).</summary>
public sealed class CommonPasswordValidator : IPasswordValidator<User>
{
    public const string ErrorCode = "CommonPassword";

    private static readonly Lazy<HashSet<string>> Passwords = new(Load);

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password)
        => Task.FromResult(password is not null && Passwords.Value.Contains(password.Trim())
            ? IdentityResult.Failed(new IdentityError { Code = ErrorCode, Description = "Mot de passe trop courant." })
            : IdentityResult.Success);

    private static HashSet<string> Load()
    {
        using var stream = typeof(CommonPasswordValidator).Assembly.GetManifestResourceStream("common-passwords.txt")
            ?? throw new InvalidOperationException("Ressource common-passwords.txt absente.");
        using var reader = new StreamReader(stream);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0)
            {
                set.Add(line.Trim());
            }
        }

        return set;
    }
}
