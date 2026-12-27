using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.Middleware;

try
{
	var serviceProvider = ConfigureServices();
	var commandDispatcher = serviceProvider.GetRequiredService<ICommandDispatcher>();
	await commandDispatcher.Dispatch(new DoSomethingImportantCommand("handle exceptions"), CancellationToken.None);
}
catch (Exception ex)
{
	Console.ForegroundColor = ConsoleColor.Red;
	Console.WriteLine($"An error occurred: {ex.Message}");
	Console.WriteLine(ex.StackTrace);
	Console.ResetColor();
}

// put breakpoint here
var y = 0;

IServiceProvider ConfigureServices()
{
	var services = new ServiceCollection();

	// Register command and query handlers
	services.AddCommandHandler<DoSomethingImportantCommand, DoSomethingImportantCommandHandler>();
	//services.AddTransient<IQueryHandler<MyQuery, MyQueryResult>, MyQueryHandler>();

	// Register the command dispatcher and its middlewares
	services.AddCommandPipeline();
	//services.AddTransient<IQueryMiddleware<MyQuery, MyQueryResult>, LoggingQueryMiddleware<MyQuery, MyQueryResult>>();

	// Register the query dispatcher
	services.AddTransient<IQueryDispatcher, QueryDispatcher>();

	// Register the logging services
	//services.AddLogging(configure => configure.AddConsole());
	services.AddLogging(configure =>
	{
		configure.AddConsole(options =>
		{
			//options.IncludeScopes = true;
			//options.DisableColors = false;
			//options.TimestampFormat = "[HH:mm:ss] ";

			// This line ensures that log messages are written immediately and aren't buffered.
			options.LogToStandardErrorThreshold = LogLevel.None;
		});
		configure.SetMinimumLevel(LogLevel.Trace);
	});
	return services.BuildServiceProvider();
}
