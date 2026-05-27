namespace IologyDemo.Application.Common.Abstractions;

public interface IDateTime
{
    public DateTimeOffset UtcNow { get; }
}
