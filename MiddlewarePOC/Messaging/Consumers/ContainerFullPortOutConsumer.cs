using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Messaging.Events;

namespace MiddlewarePOC.Messaging.Consumers;

// Integration event consumer
class ContainerFullPortOutConsumer : KafkaConsumer<ContainerFullPortOut, RecordPortOutCommand>
{
	public ContainerFullPortOutConsumer(ConsumerConfig config, IServiceScopeFactory scopes, ILogger<ContainerFullPortOutConsumer> logger)
		: base(config, scopes, logger) { }

	protected override string Topic => Topics.ContainerFullPortOut;

	protected override RecordPortOutCommand ToCommand(ContainerFullPortOut @event) =>
		new(@event.EventId, @event.ShipmentId, @event.ContainerNumber, @event.Port);
}
