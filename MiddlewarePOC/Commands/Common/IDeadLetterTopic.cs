namespace MiddlewarePOC.Commands.Common;

// Where a command goes when trying it again would never help.
public interface IDeadLetterTopic
{
	Task<Result> Send<TCommand>(TCommand command, Error error, CancellationToken cancellation) where TCommand : ICommand;
}
