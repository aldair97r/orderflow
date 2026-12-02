namespace OrderFlow.BuildingBlocks.Infrastructure.Messaging;

public interface IIntegrationEventMapper
{
    IEnumerable<object> Map(IHasDomainEvents aggregate, IDomainEvent domainEvent);
}