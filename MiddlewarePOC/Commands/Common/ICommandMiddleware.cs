using MiddlewarePOC.Commands.Common;

public interface ICommandMiddleware<TCommand> where TCommand : ICommand
{
	Task<Result> Handle(TCommand command, CancellationToken cancellationToken, Func<TCommand, CancellationToken, Task<Result>> next);
}
