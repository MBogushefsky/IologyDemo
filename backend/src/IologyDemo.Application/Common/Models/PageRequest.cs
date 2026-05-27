namespace IologyDemo.Application.Common.Models;

public sealed record PageRequest(int Page, int PageSize)
{
    public const int MinPage = 1;
    public const int MinPageSize = 1;
    public const int MaxPageSize = 200;
    public const int DefaultPageSize = 25;

    public static PageRequest Default => new(MinPage, DefaultPageSize);

    public int Skip => (Math.Max(Page, MinPage) - 1) * Math.Clamp(PageSize, MinPageSize, MaxPageSize);
    public int Take => Math.Clamp(PageSize, MinPageSize, MaxPageSize);
}
