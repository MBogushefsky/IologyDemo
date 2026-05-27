using IologyDemo.Domain.Products;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IologyDemo.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Products");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .HasConversion(id => id.Value, v => new ProductId(v))
            .ValueGeneratedNever();

        builder.Property(p => p.Sku)
            .HasConversion(s => s.Value, v => Sku.Create(v).Value)
            .HasMaxLength(Sku.MaxLength)
            .IsRequired();
        builder.HasIndex(p => p.Sku).IsUnique();

        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Product.DescriptionMaxLength).IsRequired();

        builder.OwnsOne(p => p.Price, price =>
        {
            price.Property(m => m.Amount).HasColumnName("PriceAmount")
                .HasPrecision(20, Money.MaxFractionalDigits).IsRequired();
            price.Property(m => m.Currency).HasColumnName("PriceCurrency")
                .HasMaxLength(3).IsRequired();
        });

        builder.Property(p => p.StockOnHand).IsRequired();
        builder.Property(p => p.Category).HasConversion<int>();
        builder.Property(p => p.CreatedAtUtc).IsRequired();
        builder.Property(p => p.UpdatedAtUtc).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion();

        // Covers ListProducts category filter — the hottest catalog filter path.
        builder.HasIndex(p => p.Category);
        // Covers NewestFirst sort for catalog "what's new" sections.
        builder.HasIndex(p => p.CreatedAtUtc);

        builder.Ignore(p => p.DomainEvents);
    }
}
