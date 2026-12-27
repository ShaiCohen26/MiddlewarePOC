using System.Collections.Concurrent;
using MiddlewarePOC.Commands.Common;

namespace MiddlewarePOC.Commands.InMemory;

// Stands in for the Kafka topic in the example and the tests.
class InMemoryDeadLetterTopic : IDeadLetterTopic
{
	private readonly ConcurrentQueue<(ICommand Command, Error Error)> _messages = new();

	public IReadOnlyCollection<(ICommand Command, Error Error)> Messages => _messages;

	public Task<Result> Send<TCommand>(TCommand command, Error error, CancellationToken cancellation) where TCommand : ICommand
	{
		_messages.Enqueue((command, error));
		return Task.FromResult(Result.Success());
	}
}
