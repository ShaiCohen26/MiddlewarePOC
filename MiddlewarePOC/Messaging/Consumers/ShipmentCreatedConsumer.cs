using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Messaging.Events;

namespace MiddlewarePOC.Messaging.Consumers;

// Integration event consumer
class ShipmentCreatedConsumer : KafkaConsumer<ShipmentCreated, AnnounceShipmentCommand>
{
	public ShipmentCreatedConsumer(ConsumerConfig config, IServiceScopeFactory scopes, ILogger<ShipmentCreatedConsumer> logger)
		: base(config, scopes, logger) { }

	protected override string Topic => Topics.ShipmentCreated;

	protected override AnnounceShipmentCommand ToCommand(ShipmentCreated @event) =>
		new(@event.EventId, @event.ShipmentId, @event.ContainerNumber);
}
