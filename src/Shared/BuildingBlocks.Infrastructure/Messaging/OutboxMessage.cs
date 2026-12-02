namespace OrderFlow.BuildingBlocks.Infrastructure.Messaging;

public sealed class OutboxMessage
{
    public Guid Id { get; init; } // será el MessageId en RabbitMQ: la clave de deduplicación del Inbox
    public required string Type { get; init; }
    public required string Content { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }
}