using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Models.Content;

namespace EnglishBridge.Tests.Fixtures;

/// <summary>Acteur fixe pour les tests de services : le propriétaire, l'IA ou la plateforme.</summary>
public sealed class TestActor(ActorType actorType, Guid? actorId) : ICurrentUserService
{
    public static readonly Guid OwnerId = Guid.Parse("00000000-0000-7000-8000-000000000001");

    public static TestActor Owner { get; } = new(ActorType.User, OwnerId);

    public static TestActor Ai { get; } = new(ActorType.Ai, Guid.Parse("00000000-0000-7000-8000-0000000000a1"));

    public ActorType ActorType { get; } = actorType;

    public Guid? ActorId { get; } = actorId;

    public bool HasInvalidToken => false;
}
