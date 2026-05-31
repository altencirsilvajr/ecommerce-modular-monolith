using ECommerce.Modules.Orders.Domain.Orders;
using ECommerce.Shared.Idempotency;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Orders.Infrastructure.Persistence;

public sealed class OrdersDbContext : DbContext
{
    public OrdersDbContext(DbContextOptions<OrdersDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("orders");

        modelBuilder.Entity<Order>(builder =>
        {
            builder.ToTable("orders");
            builder.HasKey(order => order.Id);
            builder.Property(order => order.Id)
                .HasConversion(id => id.Value, value => new OrderId(value))
                .ValueGeneratedNever();
            builder.Property(order => order.CustomerId)
                .HasConversion(id => id.Value, value => new CustomerId(value))
                .IsRequired();
            builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(64).IsRequired();
            builder.Property(order => order.CreatedAt).IsRequired();
            builder.Property(order => order.Version).IsConcurrencyToken().IsRequired();
            builder.Navigation(order => order.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.HasMany(order => order.Items)
                .WithOne()
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(builder =>
        {
            builder.ToTable("order_items");
            builder.HasKey(item => item.Id);
            builder.Property(item => item.Id).ValueGeneratedNever();
            builder.Property(item => item.OrderId)
                .HasConversion(id => id.Value, value => new OrderId(value))
                .IsRequired();
            builder.Property(item => item.ProductId).IsRequired();
            builder.Property(item => item.ProductName).HasMaxLength(200).IsRequired();
            builder.Property(item => item.Quantity).IsRequired();
            builder.OwnsOne(item => item.UnitPrice, money =>
            {
                money.Property(value => value.Amount).HasColumnName("unit_price_amount").HasPrecision(18, 2).IsRequired();
                money.Property(value => value.Currency).HasColumnName("unit_price_currency").HasMaxLength(3).IsRequired();
            });
        });

        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages", "shared");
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
            builder.ToTable("inbox_messages", "shared");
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
            builder.ToTable("idempotency_records", "shared");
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
