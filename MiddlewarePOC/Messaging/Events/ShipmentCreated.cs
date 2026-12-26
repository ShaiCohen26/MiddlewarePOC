using MiddlewarePOC.Messaging.Common;

namespace MiddlewarePOC.Messaging.Events;

// Integration event: another service created a shipment.
record ShipmentCreated(Guid EventId, string ShipmentId, string ContainerNumber) : IEvent
{
	string IEvent.AggregateId => ShipmentId;
}
