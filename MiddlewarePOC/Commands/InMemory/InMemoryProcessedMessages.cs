using System.Collections.Concurrent;
using MiddlewarePOC.Commands.Common;

namespace MiddlewarePOC.Commands.InMemory;

// Stands in for the database in the example and the tests.
class InMemoryProcessedMessages : IProcessedMessages
{
	private readonly ConcurrentDictionary<(string ShipmentId, Guid MessageId), bool> _messages = new();

	public void Add(string shipmentId, Guid messageId) => _messages[(shipmentId, messageId)] = true;

	public Task<Result<bool>> Contains(string shipmentId, Guid messageId, CancellationToken cancellation) =>
		Task.FromResult(Result<bool>.Success(_messages.ContainsKey((shipmentId, messageId))));
}
