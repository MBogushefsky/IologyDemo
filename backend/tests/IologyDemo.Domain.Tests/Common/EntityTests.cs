namespace IologyDemo.Domain.Tests.Common;

public sealed class EntityTests
{
    private sealed class SampleEntity : Entity<Guid>
    {
        public SampleEntity(Guid id) : base(id) { }
        public void Emit(IDomainEvent evt) => RaiseDomainEvent(evt);
    }

    private sealed record SampleEvent : IDomainEvent
    {
        public Guid EventId { get; } = Guid.NewGuid();
        public DateTimeOffset OccurredOnUtc { get; } = DateTimeOffset.UtcNow;
    }

    [Fact]
    public void Equality_SameIdSameType_AreEqual()
    {
        Guid id = Guid.NewGuid();

        SampleEntity a = new(id);
        SampleEntity b = new(id);

        a.Should().Be(b);
        (a == b).Should().BeTrue();
    }

    [Fact]
    public void Equality_DifferentId_NotEqual()
    {
        SampleEntity a = new(Guid.NewGuid());
        SampleEntity b = new(Guid.NewGuid());

        a.Should().NotBe(b);
    }

    [Fact]
    public void RaiseDomainEvent_AddsAndReports()
    {
        SampleEntity entity = new(Guid.NewGuid());
        SampleEvent evt = new();

        entity.Emit(evt);

        entity.DomainEvents.Should().ContainSingle().Which.Should().BeSameAs(evt);
    }

    [Fact]
    public void ClearDomainEvents_RemovesAll()
    {
        SampleEntity entity = new(Guid.NewGuid());
        entity.Emit(new SampleEvent());
        entity.Emit(new SampleEvent());

        entity.ClearDomainEvents();

        entity.DomainEvents.Should().BeEmpty();
    }
}
