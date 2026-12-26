using System.Text.Json;
using Confluent.Kafka;
using MiddlewarePOC.Messaging.Common;

namespace MiddlewarePOC.Messaging;

// The one producer every event goes through. Registered as a singleton.
class KafkaEventPublisher : IEventPublisher
{
	private readonly IProducer<string, string> _producer;

	public KafkaEventPublisher(IProducer<string, string> producer) => _producer = producer;

	public Task Publish<TEvent>(string topic, TEvent @event, CancellationToken cancellation) where TEvent : IEvent
	{
		var message = new Message<string, string>
		{
			// Same aggregate, same partition, so its events stay in order.
			Key = @event.AggregateId,
			Value = JsonSerializer.Serialize(@event)
		};

		// Completes once the broker has the message, throws if it could not be delivered.
		return _producer.ProduceAsync(topic, message, cancellation);
	}
}
