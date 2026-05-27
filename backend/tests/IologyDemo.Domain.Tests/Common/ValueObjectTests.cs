namespace IologyDemo.Domain.Tests.Common;

public sealed class ValueObjectTests
{
    private sealed class Coordinate : ValueObject
    {
        public Coordinate(int x, int y)
        {
            X = x;
            Y = y;
        }
        public int X { get; }
        public int Y { get; }
        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return X;
            yield return Y;
        }
    }

    [Fact]
    public void Equality_SameComponents_AreEqual()
    {
        Coordinate a = new(1, 2);
        Coordinate b = new(1, 2);

        a.Should().Be(b);
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentComponents_NotEqual()
    {
        Coordinate a = new(1, 2);
        Coordinate b = new(1, 3);

        a.Should().NotBe(b);
    }

    [Fact]
    public void Operators_EqualityAndInequality_Work()
    {
        Coordinate a = new(0, 0);
        Coordinate b = new(0, 0);
        Coordinate c = new(1, 0);

        (a == b).Should().BeTrue();
        (a != c).Should().BeTrue();
    }
}
