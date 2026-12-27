using Microsoft.Extensions.DependencyInjection;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.Middleware;

namespace MiddlewarePOC.Commands;

static class CommandPipelineRegistration
{
	// The dispatcher and the middlewares that wrap every command, outermost first.
	// The caller also registers an IDeadLetterTopic and an IProcessedMessages.
	public static IServiceCollection AddCommandPipeline(this IServiceCollection services)
	{
		services.AddTransient<ICommandDispatcher, CommandDispatcher>();
		services.AddTransient(typeof(ICommandMiddleware<>), typeof(LoggingCommandMiddleware<>));
		services.AddTransient(typeof(ICommandMiddleware<>), typeof(DeadLetterCommandMiddleware<>));
		services.AddTransient(typeof(ICommandMiddleware<>), typeof(DuplicateCheckCommandMiddleware<>));
		return services;
	}

	public static IServiceCollection AddCommandHandler<TCommand, THandler>(this IServiceCollection services)
		where TCommand : ICommand
		where THandler : class, ICommandHandler<TCommand> =>
		services.AddTransient<ICommandHandler<TCommand>, THandler>();
}
