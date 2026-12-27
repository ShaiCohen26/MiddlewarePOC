using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands.Common;

namespace MiddlewarePOC.Commands.Middleware;

// Looks at the result on the way out and moves a command that failed for good to the dead-letter topic.
// A transient failure goes back to the caller untouched, so the message can wait and be tried again.
public class DeadLetterCommandMiddleware<TCommand> : ICommandMiddleware<TCommand> where TCommand : ICommand
{
	private readonly IDeadLetterTopic _deadLetters;
	private readonly ILogger _logger;

	public DeadLetterCommandMiddleware(IDeadLetterTopic deadLetters, ILogger<DeadLetterCommandMiddleware<TCommand>> logger)
	{
		_deadLetters = deadLetters;
		_logger = logger;
	}

	public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken, Func<TCommand, CancellationToken, Task<Result>> next)
	{
		var result = await next(command, cancellationToken);
		if (result.Error is null or { IsTransient: true })
			return result;

		var sent = await _deadLetters.Send(command, result.Error, cancellationToken);
		if (!sent.IsSuccess)
		{
			// The message is stored nowhere else yet, so the caller must not treat it as done.
			return Result.Failure(new Error("dead-letter-failed", $"{result.Error.Message} Dead-lettering failed too: {sent.Error!.Message}", IsTransient: true));
		}

		_logger.LogWarning($"Dead-lettered command: {typeof(TCommand).Name}, message {command.MessageId}");
		return result;
	}
}
