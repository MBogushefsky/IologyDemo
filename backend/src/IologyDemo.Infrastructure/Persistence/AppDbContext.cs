using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Common;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;
using Microsoft.Extensions.DependencyInjection;

namespace IologyDemo.Infrastructure.Persistence;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IServiceProvider? services = null)
    : DbContext(options), IApplicationDbContext
{
    private readonly IServiceProvider? _services = services;

    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        List<IDomainEvent> domainEvents = CollectAndClearDomainEvents();
        int affected = await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (domainEvents.Count > 0 && _services is not null)
        {
            IDomainEventDispatcher? dispatcher = _services.GetService<IDomainEventDispatcher>();
            if (dispatcher is not null)
            {
                await dispatcher.DispatchAsync(domainEvents, cancellationToken).ConfigureAwait(false);
            }
        }
        return affected;
    }

    private List<IDomainEvent> CollectAndClearDomainEvents()
    {
        List<IHasDomainEvents> aggregates = [.. ChangeTracker
            .Entries()
            .Select(entry => entry.Entity)
            .OfType<IHasDomainEvents>()
            .Where(entity => entity.DomainEvents.Count > 0)];

        List<IDomainEvent> drained = [.. aggregates.SelectMany(a => a.DomainEvents)];
        foreach (IHasDomainEvents aggregate in aggregates)
        {
            aggregate.ClearDomainEvents();
        }
        return drained;
    }
}
