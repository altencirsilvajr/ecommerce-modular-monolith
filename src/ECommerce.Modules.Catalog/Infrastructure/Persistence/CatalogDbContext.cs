using ECommerce.Modules.Catalog.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("catalog");

        modelBuilder.Entity<Product>(builder =>
        {
            builder.ToTable("products");
            builder.HasKey(product => product.Id);
            builder.Property(product => product.Id)
                .HasConversion(id => id.Value, value => new ProductId(value))
                .ValueGeneratedNever();

            builder.Property(product => product.Name).HasMaxLength(200).IsRequired();
            builder.Property(product => product.Description).HasMaxLength(1000).IsRequired();
            builder.Property(product => product.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

            builder.OwnsOne(product => product.Sku, sku =>
            {
                sku.Property(value => value.Value).HasColumnName("sku").HasMaxLength(64).IsRequired();
                sku.HasIndex(value => value.Value).IsUnique();
            });

            builder.OwnsOne(product => product.Price, price =>
            {
                price.Property(value => value.Amount).HasColumnName("price_amount").HasPrecision(18, 2).IsRequired();
                price.Property(value => value.Currency).HasColumnName("price_currency").HasMaxLength(3).IsRequired();
            });
        });
    }
}
