namespace IologyDemo.Domain.Tests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Success_NoValue_ProducesSuccessfulResult()
    {
        Result result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_WithError_ProducesFailureResult()
    {
        Error error = Error.Validation("X.Bad", "Bad");

        Result result = Result.Failure(error);

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
    }

    [Fact]
    public void Success_WithValue_ExposesValue()
    {
        Result<int> result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_GenericValue_AccessingValueThrows()
    {
        Result<int> result = Result<int>.Failure(Error.Failure("X", "bad"));

        Action act = () => _ = result.Value;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ImplicitConversion_FromValue_ProducesSuccess()
    {
        Result<string> result = "hello";

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("hello");
    }

    [Fact]
    public void ImplicitConversion_FromError_ProducesFailure()
    {
        Error error = Error.NotFound("X.NotFound", "Missing");

        Result<string> result = error;

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
    }

    [Fact]
    public void Constructor_FailureWithNoError_Throws()
    {
        Action act = () => Result.Failure(Error.None);

        act.Should().Throw<InvalidOperationException>();
    }
}
