using Microsoft.EntityFrameworkCore;

namespace OrderFlow.BuildingBlocks.Infrastructure.Messaging;

public static class MessagingModelBuilderExtensions
{
    public static ModelBuilder AddOutboxAndInbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(outbox =>
        {
            outbox.ToTable("outbox_messages");
            outbox.HasKey(m => m.Id);
            outbox.Property(m => m.Id).ValueGeneratedNever();
            outbox.Property(m => m.Type).HasMaxLength(500);
            outbox.Property(m => m.Content).HasColumnType("jsonb");
            outbox.Property(m => m.Error).HasMaxLength(2000);
            // Índice parcial: solo indexa lo pendiente, así sigue siendo pequeño aunque la tabla crezca.
            outbox.HasIndex(m => m.Id).HasFilter("processed_at IS NULL").HasDatabaseName("ix_outbox_messages_pending");
        });

        modelBuilder.Entity<InboxMessage>(inbox =>
        {
            inbox.ToTable("inbox_messages");
            inbox.HasKey(m => new { m.MessageId, m.Consumer });
            inbox.Property(m => m.Consumer).HasMaxLength(200);
        });

        return modelBuilder;
    }
}