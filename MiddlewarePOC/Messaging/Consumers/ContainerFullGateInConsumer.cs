using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Messaging.Events;

namespace MiddlewarePOC.Messaging.Consumers;

// Domain event consumer
class ContainerFullGateInConsumer : KafkaConsumer<ContainerFullGateIn, ReserveDockCommand>
{
	public ContainerFullGateInConsumer(ConsumerConfig config, IServiceScopeFactory scopes, ILogger<ContainerFullGateInConsumer> logger)
		: base(config, scopes, logger) { }

	protected override string Topic => Topics.ContainerFullGateIn;

	protected override ReserveDockCommand ToCommand(ContainerFullGateIn @event) =>
		new(@event.EventId, @event.ShipmentId, @event.ContainerNumber);
}
