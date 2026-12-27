using Microsoft.Extensions.DependencyInjection;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.Middleware;

namespace MiddlewarePOC.Commands;

static class CommandPipelineRegistration
{
	// The dispatcher and the middlewares that wrap every command. The first one registered is the outermost.
	public static IServiceCollection AddCommandPipeline(this IServiceCollection services)
	{
		services.AddTransient<ICommandDispatcher, CommandDispatcher>();
		services.AddTransient(typeof(ICommandMiddleware<>), typeof(LoggingCommandMiddleware<>));
		return services;
	}

	public static IServiceCollection AddCommandHandler<TCommand, THandler>(this IServiceCollection services)
		where THandler : class, ICommandHandler<TCommand> =>
		services.AddTransient<ICommandHandler<TCommand>, THandler>();
}
