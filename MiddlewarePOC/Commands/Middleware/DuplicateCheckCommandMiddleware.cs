using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands.Common;

namespace MiddlewarePOC.Commands.Middleware;

// Kafka can deliver a message more than once. The second time, its command is skipped and counts as a success.
public class DuplicateCheckCommandMiddleware<TCommand> : ICommandMiddleware<TCommand> where TCommand : ICommand
{
	private readonly IProcessedMessages _processedMessages;
	private readonly ILogger _logger;

	public DuplicateCheckCommandMiddleware(IProcessedMessages processedMessages, ILogger<DuplicateCheckCommandMiddleware<TCommand>> logger)
	{
		_processedMessages = processedMessages;
		_logger = logger;
	}

	public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken, Func<TCommand, CancellationToken, Task<Result>> next)
	{
		var processed = await _processedMessages.Contains(command.ShipmentId, command.MessageId, cancellationToken);
		if (!processed.IsSuccess)
			return processed;

		if (processed.Value)
		{
			_logger.LogInformation($"Skipping duplicate command: {typeof(TCommand).Name}, message {command.MessageId}");
			return Result.Success();
		}

		return await next(command, cancellationToken);
	}
}
