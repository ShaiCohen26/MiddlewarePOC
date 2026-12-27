namespace MiddlewarePOC.Commands.Common;

public interface ICommand
{
	// The id of the message this command came from. The duplicate check uses it.
	Guid MessageId { get; }

	// The container visit this command is about. Processed messages are stored per shipment.
	string ShipmentId { get; }
}
