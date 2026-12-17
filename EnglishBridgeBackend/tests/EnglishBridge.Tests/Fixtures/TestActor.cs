using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Acteur fixe pour les tests de services : un administrateur, l'IA ou la plateforme.</summary>
public sealed class TestActor(ActorType actorType, Guid? actorId, bool isAdmin = false) : ICurrentUserService
{
    public static readonly Guid AdminId = Guid.Parse("0193f1a0-0000-7000-8000-0000000000ad");

    public static TestActor Admin { get; } = new(ActorType.User, AdminId, isAdmin: true);

    public static TestActor Ai { get; } = new(ActorType.Ai, null);

    public ActorType ActorType { get; } = actorType;

    public Guid? ActorId { get; } = actorId;

    public bool IsAdmin { get; } = isAdmin;
}
