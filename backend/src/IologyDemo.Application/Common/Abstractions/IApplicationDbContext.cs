using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Common.Abstractions;

public interface IApplicationDbContext
{
    public DbSet<User> Users { get; }
    public DbSet<Product> Products { get; }
    public DbSet<Order> Orders { get; }
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
