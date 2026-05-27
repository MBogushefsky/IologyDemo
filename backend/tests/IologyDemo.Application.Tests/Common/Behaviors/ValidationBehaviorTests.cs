using FluentValidation;
using IologyDemo.Application.Common.Behaviors;
using MediatR;

namespace IologyDemo.Application.Tests.Common.Behaviors;

public sealed class ValidationBehaviorTests
{
    public sealed record SampleCommand(string Name) : IRequest<string>;

    public sealed class SampleValidator : AbstractValidator<SampleCommand>
    {
        public SampleValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
        }
    }

    [Fact]
    public async Task When_valid_request_pipeline_proceeds()
    {
        ValidationBehavior<SampleCommand, string> behavior = new([new SampleValidator()]);

        string response = await behavior.Handle(
            new SampleCommand("ok"),
            () => Task.FromResult("done"),
            CancellationToken.None);

        response.Should().Be("done");
    }

    [Fact]
    public async Task When_invalid_request_validation_exception_is_thrown()
    {
        ValidationBehavior<SampleCommand, string> behavior = new([new SampleValidator()]);

        Func<Task> act = async () => await behavior.Handle(
            new SampleCommand(string.Empty),
            () => Task.FromResult("done"),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task When_no_validators_pipeline_proceeds()
    {
        ValidationBehavior<SampleCommand, string> behavior = new([]);

        string response = await behavior.Handle(
            new SampleCommand("anything"),
            () => Task.FromResult("done"),
            CancellationToken.None);

        response.Should().Be("done");
    }
}
