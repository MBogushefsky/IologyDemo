using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IologyDemo.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id)
            .HasConversion(id => id.Value, v => new OrderId(v))
            .ValueGeneratedNever();

        builder.Property(o => o.CustomerId)
            .HasConversion(id => id.Value, v => new UserId(v))
            .IsRequired();
        // Composite covers ListUserOrders (filter by customer, order by date DESC) without filesort.
        builder.HasIndex(o => new { o.CustomerId, o.CreatedAtUtc });

        builder.Property(o => o.Currency).HasMaxLength(3).IsRequired();
        builder.Property(o => o.Status).HasConversion<int>();

        builder.Property(o => o.CreatedAtUtc).IsRequired();
        builder.Property(o => o.UpdatedAtUtc).IsRequired();
        builder.Property(o => o.ShippedAtUtc);
        builder.Property(o => o.DeliveredAtUtc);
        builder.Property(o => o.CancelledAtUtc);
        builder.Property(o => o.CancellationReason)
            .HasMaxLength(Order.CancellationReasonMaxLength);
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.OwnsMany(o => o.Items, items =>
        {
            items.ToTable("OrderItems");
            items.WithOwner().HasForeignKey("OrderId");
            items.HasKey(i => i.Id);
            items.Property(i => i.Id).ValueGeneratedNever();
            items.Property(i => i.ProductId)
                .HasConversion(id => id.Value, v => new ProductId(v))
                .IsRequired();
            items.Property(i => i.ProductNameSnapshot).HasMaxLength(200).IsRequired();
            items.Property(i => i.SkuSnapshot).HasMaxLength(Sku.MaxLength).IsRequired();
            items.OwnsOne(i => i.UnitPriceSnapshot, m =>
            {
                m.Property(x => x.Amount).HasColumnName("UnitPriceAmount")
                    .HasPrecision(20, Money.MaxFractionalDigits).IsRequired();
                m.Property(x => x.Currency).HasColumnName("Currency")
                    .HasMaxLength(3).IsRequired();
            });
            items.Property(i => i.Quantity).IsRequired();
        });

        builder.Ignore(o => o.DomainEvents);
        builder.Ignore(o => o.Total);
    }
}
