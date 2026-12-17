using EnglishBridge.Entities.Data;

namespace EnglishBridge.Tests.Services;

public sealed class EntityBaseTests
{
    private sealed class SampleEntity : EntityBase;

    [Fact]
    public void NewEntity_HasNonEmptyVersion7Id()
    {
        var entity = new SampleEntity();

        entity.Id.ShouldNotBe(Guid.Empty);
        entity.Id.Version.ShouldBe(7);
    }

    [Fact]
    public async Task NewEntities_CreatedOneAfterAnother_HaveIncreasingIds()
    {
        var first = new SampleEntity();
        await Task.Delay(5, TestContext.Current.CancellationToken);
        var second = new SampleEntity();

        second.Id.CompareTo(first.Id).ShouldBePositive();
    }
}
