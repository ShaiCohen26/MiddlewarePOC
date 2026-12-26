namespace MiddlewarePOC.Messaging;

// One event type per topic, so a consumer always knows what it is deserializing.
static class Topics
{
	public const string ShipmentCreated = "shipment-created";
	public const string ContainerFullPortOut = "container-full-port-out";
	public const string ContainerFullGateIn = "container-full-gate-in";
}
