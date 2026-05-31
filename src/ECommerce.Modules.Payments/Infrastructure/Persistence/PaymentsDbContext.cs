using ECommerce.Modules.Payments.Domain.Payments;
using ECommerce.Shared.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Modules.Payments.Infrastructure.Persistence;

public sealed class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payments");

        modelBuilder.Entity<Payment>(builder =>
        {
            builder.ToTable("payments");
            builder.HasKey(payment => payment.Id);
            builder.Property(payment => payment.Id).ValueGeneratedNever();
            builder.Property(payment => payment.OrderId).IsRequired();
            builder.HasIndex(payment => payment.OrderId).IsUnique();
            builder.Property(payment => payment.Amount).HasPrecision(18, 2).IsRequired();
            builder.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(payment => payment.CreatedAt).IsRequired();
            builder.Property(payment => payment.Version).IsConcurrencyToken().IsRequired();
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
    }
}
