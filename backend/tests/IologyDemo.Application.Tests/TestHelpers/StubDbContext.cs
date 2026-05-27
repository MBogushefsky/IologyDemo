using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Tests.TestHelpers;

public sealed class StubDbContext : DbContext, IApplicationDbContext
{
    public StubDbContext(DbContextOptions<StubDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    public static StubDbContext NewInMemory(string? name = null)
    {
        DbContextOptions<StubDbContext> options = new DbContextOptionsBuilder<StubDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new StubDbContext(options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<User>(b =>
        {
            b.HasKey(u => u.Id);
            b.Property(u => u.Id).HasConversion(id => id.Value, v => new UserId(v));
            b.Property(u => u.Email).HasConversion(e => e.Value, v => Email.Create(v).Value);
            b.OwnsOne(u => u.FullName);
            b.Property(u => u.PasswordHash).HasConversion(p => p.Value, v => PasswordHash.FromHashed(v).Value);
            b.OwnsMany(u => u.RefreshTokens, t =>
            {
                t.HasKey(rt => rt.Id);
                t.WithOwner().HasForeignKey("UserId");
            });
            b.Ignore(u => u.DomainEvents);
        });

        modelBuilder.Entity<Product>(b =>
        {
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).HasConversion(id => id.Value, v => new ProductId(v));
            b.Property(p => p.Sku).HasConversion(s => s.Value, v => Sku.Create(v).Value);
            b.OwnsOne(p => p.Price);
            b.Ignore(p => p.DomainEvents);
        });

        modelBuilder.Entity<Order>(b =>
        {
            b.HasKey(o => o.Id);
            b.Property(o => o.Id).HasConversion(id => id.Value, v => new OrderId(v));
            b.Property(o => o.CustomerId).HasConversion(id => id.Value, v => new UserId(v));
            b.OwnsMany(o => o.Items, items =>
            {
                items.HasKey(i => i.Id);
                items.WithOwner().HasForeignKey("OrderId");
                items.Property(i => i.ProductId).HasConversion(id => id.Value, v => new ProductId(v));
                items.OwnsOne(i => i.UnitPriceSnapshot);
            });
            b.Ignore(o => o.DomainEvents);
            b.Ignore(o => o.Total);
        });
    }
}
