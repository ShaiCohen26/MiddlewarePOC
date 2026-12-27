namespace MiddlewarePOC.Commands.Common;

// Read-only on purpose. The handler's save writes the marker together with the state it changed,
// so a message counts as processed only if its change was saved.
public interface IProcessedMessages
{
	Task<Result<bool>> Contains(string shipmentId, Guid messageId, CancellationToken cancellation);
}
