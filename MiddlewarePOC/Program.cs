using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.InMemory;
using MiddlewarePOC.Commands.Middleware;

try
{
	var serviceProvider = ConfigureServices();
	var commandDispatcher = serviceProvider.GetRequiredService<ICommandDispatcher>();

	var command = new DoSomethingImportantCommand(Guid.NewGuid(), "SH-1042", "open the gate");
	await commandDispatcher.Dispatch(command, CancellationToken.None);

	// The same message again: skipped
	await commandDispatcher.Dispatch(command, CancellationToken.None);

	// A command that can never work: dead-lettered
	await commandDispatcher.Dispatch(new DoSomethingImportantCommand(Guid.NewGuid(), "SH-1042", ""), CancellationToken.None);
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
	services.AddSingleton<InMemoryProcessedMessages>();
	services.AddSingleton<IProcessedMessages>(provider => provider.GetRequiredService<InMemoryProcessedMessages>());
	services.AddSingleton<IDeadLetterTopic, InMemoryDeadLetterTopic>();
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
