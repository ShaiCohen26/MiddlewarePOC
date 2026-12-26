namespace MiddlewarePOC.Messaging.Common;

interface IEvent
{
	// Travels in the payload. The duplicate check would use it.
	Guid EventId { get; }

	// Becomes the Kafka message key.
	string AggregateId { get; }
}
