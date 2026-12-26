using MiddlewarePOC.Messaging.Common;

namespace MiddlewarePOC.Messaging.Events;

// Domain event: the full container came in through the yard gate. Raised and consumed by the yard service.
record ContainerFullGateIn(Guid EventId, string ShipmentId, string ContainerNumber, string Gate) : IEvent
{
	string IEvent.AggregateId => ShipmentId;
}
