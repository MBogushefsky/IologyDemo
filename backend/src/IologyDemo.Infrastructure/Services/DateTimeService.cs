using IologyDemo.Application.Common.Abstractions;

namespace IologyDemo.Infrastructure.Services;

public sealed class DateTimeService : IDateTime
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
