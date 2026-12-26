using MiddlewarePOC.Messaging.Common;

namespace MiddlewarePOC.Messaging.Events;

// Integration event: the full container left the port.
record ContainerFullPortOut(Guid EventId, string ShipmentId, string ContainerNumber, string Port) : IEvent
{
	string IEvent.AggregateId => ShipmentId;
}
