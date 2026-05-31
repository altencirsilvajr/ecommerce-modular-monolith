using ECommerce.Modules.Inventory.Domain.StockItems;
using ECommerce.Shared.Idempotency;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");

        modelBuilder.Entity<StockItem>(builder =>
        {
            builder.ToTable("stock_items");
            builder.HasKey(stockItem => stockItem.Id);
            builder.Property(stockItem => stockItem.ProductId).ValueGeneratedNever();
            builder.Property(stockItem => stockItem.AvailableQuantity).IsRequired();
            builder.Property(stockItem => stockItem.ReservedQuantity).IsRequired();
            builder.Property(stockItem => stockItem.Version).IsConcurrencyToken().IsRequired();
            builder.Property(stockItem => stockItem.UpdatedAt).IsRequired();
            builder.Navigation(stockItem => stockItem.Reservations).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.HasMany(stockItem => stockItem.Reservations)
                .WithOne()
                .HasForeignKey(reservation => reservation.ProductId)
                .HasPrincipalKey(stockItem => stockItem.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StockReservation>(builder =>
        {
            builder.ToTable("stock_reservations");
            builder.HasKey(reservation => reservation.Id);
            builder.Property(reservation => reservation.Id).ValueGeneratedNever();
            builder.Property(reservation => reservation.ProductId).IsRequired();
            builder.Property(reservation => reservation.Quantity).IsRequired();
            builder.Property(reservation => reservation.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(reservation => reservation.CreatedAt).IsRequired();
            builder.HasIndex(reservation => new { reservation.ProductId, reservation.Id }).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages", "shared", table => table.ExcludeFromMigrations());
            builder.HasKey(message => message.Id);
            builder.Property(message => message.Id).ValueGeneratedNever();
            builder.Property(message => message.ModuleName).HasMaxLength(100).IsRequired();
            builder.Property(message => message.Type).HasMaxLength(500).IsRequired();
            builder.Property(message => message.Payload).HasColumnType("jsonb").IsRequired();
            builder.Property(message => message.Headers).HasColumnType("jsonb").IsRequired();
            builder.Property(message => message.OccurredOn).IsRequired();
            builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(message => message.Error).HasMaxLength(2000);
            builder.Property(message => message.CorrelationId).HasMaxLength(128).IsRequired();
            builder.HasIndex(message => new { message.Status, message.OccurredOn });
        });

        modelBuilder.Entity<InboxMessage>(builder =>
        {
            builder.ToTable("inbox_messages", "shared", table => table.ExcludeFromMigrations());
            builder.HasKey(message => message.Id);
            builder.Property(message => message.Id).ValueGeneratedNever();
            builder.Property(message => message.MessageId).IsRequired();
            builder.Property(message => message.ConsumerName).HasMaxLength(200).IsRequired();
            builder.Property(message => message.ModuleName).HasMaxLength(100).IsRequired();
            builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(message => message.Error).HasMaxLength(2000);
            builder.HasIndex(message => new { message.MessageId, message.ConsumerName }).IsUnique();
        });

        modelBuilder.Entity<IdempotencyRecord>(builder =>
        {
            builder.ToTable("idempotency_records", "shared", table => table.ExcludeFromMigrations());
            builder.HasKey(record => record.Id);
            builder.Property(record => record.Id).ValueGeneratedNever();
            builder.Property(record => record.UserId).HasMaxLength(128).IsRequired();
            builder.Property(record => record.OperationType).HasMaxLength(128).IsRequired();
            builder.Property(record => record.IdempotencyKey).HasMaxLength(200).IsRequired();
            builder.Property(record => record.RequestHash).HasMaxLength(128).IsRequired();
            builder.Property(record => record.ResponsePayload).HasColumnType("jsonb").IsRequired();
            builder.Property(record => record.StatusCode).IsRequired();
            builder.Property(record => record.CreatedAt).IsRequired();
            builder.Property(record => record.ExpiresAt).IsRequired();
            builder.HasIndex(record => new { record.UserId, record.OperationType, record.IdempotencyKey }).IsUnique();
        });
    }
}
