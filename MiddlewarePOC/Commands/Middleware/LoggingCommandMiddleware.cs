using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands.Common;

namespace MiddlewarePOC.Commands.Middleware;

public static class CommandTracing
{
	public const string SourceName = "MiddlewarePOC.Commands";

	internal static readonly ActivitySource Source = new(SourceName);
}

// Records what ran. The log scope and the trace both carry the message id, so they lead back to the original message.
public class LoggingCommandMiddleware<TCommand> : ICommandMiddleware<TCommand> where TCommand : ICommand
{
	private readonly ILogger _logger;

	public LoggingCommandMiddleware(ILogger<LoggingCommandMiddleware<TCommand>> logger)
	{
		_logger = logger;
	}

	public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken, Func<TCommand, CancellationToken, Task<Result>> next)
	{
		var name = typeof(TCommand).Name;

		using var activity = CommandTracing.Source.StartActivity(name);
		activity?.SetTag("message.id", command.MessageId);
		activity?.SetTag("shipment.id", command.ShipmentId);
		using var scope = _logger.BeginScope("Message {MessageId}, shipment {ShipmentId}", command.MessageId, command.ShipmentId);

		_logger.LogInformation($"Handling command: {name}");
		var result = await next(command, cancellationToken);

		if (result.Error is { } error)
		{
			activity?.SetStatus(ActivityStatusCode.Error, error.Code);
			_logger.LogError($"Failed command: {name}, {error.Code}: {error.Message}");
		}
		else
		{
			_logger.LogInformation($"Handled command: {name}");
		}

		return result;
	}
}
