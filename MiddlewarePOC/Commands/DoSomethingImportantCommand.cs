using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.InMemory;

namespace MiddlewarePOC.Commands;

record DoSomethingImportantCommand(Guid MessageId, string ShipmentId, string Action) : ICommand;

class DoSomethingImportantCommandHandler : ICommandHandler<DoSomethingImportantCommand>
{
	private readonly InMemoryProcessedMessages _processedMessages;
	private readonly ILogger _logger;

	public DoSomethingImportantCommandHandler(InMemoryProcessedMessages processedMessages, ILogger<DoSomethingImportantCommand> logger)
	{
		_processedMessages = processedMessages;
		_logger = logger;
	}

	public Task<Result> Handle(DoSomethingImportantCommand command, CancellationToken cancellation)
	{
		if (command.Action == "")
			return Task.FromResult(Result.Failure(new Error("no-action", "There is nothing to do.")));

		_logger.LogInformation($"I did something important: {command.Action}");

		// A real handler saves its aggregate here, and that save writes the marker in the same transaction.
		_processedMessages.Add(command.ShipmentId, command.MessageId);
		return Task.FromResult(Result.Success());
	}
}
