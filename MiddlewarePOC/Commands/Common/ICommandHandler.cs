using MiddlewarePOC.Commands.Common;

interface ICommandHandler<in TCommand> where TCommand : ICommand
{
	Task<Result> Handle(TCommand command, CancellationToken cancellation);
}
