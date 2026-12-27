using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.InMemory;
using MiddlewarePOC.Commands.Middleware;
using Xunit;

namespace MiddlewarePOC.Tests;

public class CommandPipelineTests
{
	private static readonly Error Permanent = new("bad-command", "It can never work.");
	private static readonly Error Transient = new("busy", "Try again later.", IsTransient: true);

	private readonly TestCommand _command = new(Guid.NewGuid(), "SH-1042", "a");
	private readonly List<string> _calls = new();
	private readonly InMemoryProcessedMessages _processedMessages = new();
	private readonly InMemoryDeadLetterTopic _deadLetters = new();
	private readonly RecordingLoggerProvider _logs = new();
	private Func<TestCommand, Result> _handle = _ => Result.Success();

	// The chain

	[Fact]
	public async Task Middlewares_wrap_the_handler_in_registration_order()
	{
		await Dispatch(_command, services => services
			.AddTransient<ICommandMiddleware<TestCommand>>(_ => new RecordingMiddleware("first", _calls))
			.AddTransient<ICommandMiddleware<TestCommand>>(_ => new RecordingMiddleware("second", _calls)));

		Assert.Equal(new[] { "first in", "second in", "handled a", "second out", "first out" }, _calls);
	}

	[Fact]
	public void The_steps_run_in_the_documented_order()
	{
		using var provider = BuildProvider(_ => { });

		var steps = provider.GetServices<ICommandMiddleware<TestCommand>>().Select(step => step.GetType());

		Assert.Equal(new[]
		{
			typeof(LoggingCommandMiddleware<TestCommand>),
			typeof(DeadLetterCommandMiddleware<TestCommand>),
			typeof(DuplicateCheckCommandMiddleware<TestCommand>)
		}, steps);
	}

	[Fact]
	public async Task A_middleware_can_stop_the_command_with_its_own_result()
	{
		var result = await Dispatch(_command, services => services
			.AddTransient<ICommandMiddleware<TestCommand>, StoppingMiddleware>());

		Assert.Equal(Transient, result.Error);
		Assert.Empty(_calls);
	}

	[Fact]
	public async Task A_middleware_can_pass_on_a_changed_command()
	{
		await Dispatch(_command, services => services
			.AddTransient<ICommandMiddleware<TestCommand>, RenamingMiddleware>());

		Assert.Equal(new[] { "handled renamed" }, _calls);
	}

	[Fact]
	public async Task The_callers_cancellation_token_reaches_the_handler()
	{
		using var source = new CancellationTokenSource();
		source.Cancel();

		await Assert.ThrowsAsync<OperationCanceledException>(() => Dispatch(_command, cancellation: source.Token));
	}

	[Fact]
	public async Task A_command_without_a_handler_throws()
	{
		var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
			Dispatch(new UnhandledCommand(Guid.NewGuid(), "SH-1042")));

		Assert.Contains("ICommandHandler", error.Message);
	}

	// Dead letter

	[Fact]
	public async Task A_command_that_failed_for_good_is_dead_lettered_and_the_caller_sees_the_error()
	{
		_handle = _ => Result.Failure(Permanent);

		var result = await Dispatch(_command);

		Assert.Equal(Permanent, result.Error);
		Assert.Equal(((ICommand)_command, Permanent), Assert.Single(_deadLetters.Messages));
	}

	[Fact]
	public async Task A_transient_failure_is_not_dead_lettered()
	{
		_handle = _ => Result.Failure(Transient);

		var result = await Dispatch(_command);

		Assert.Equal(Transient, result.Error);
		Assert.Empty(_deadLetters.Messages);
	}

	[Fact]
	public async Task If_dead_lettering_fails_the_failure_is_transient_so_the_message_is_not_lost()
	{
		_handle = _ => Result.Failure(Permanent);

		var result = await Dispatch(_command, services => services
			.AddSingleton<IDeadLetterTopic, BrokenDeadLetterTopic>());

		Assert.True(result.Error!.IsTransient);
	}

	// Duplicate check

	[Fact]
	public async Task A_message_that_was_already_processed_is_skipped_and_succeeds()
	{
		_processedMessages.Add(_command.ShipmentId, _command.MessageId);

		var result = await Dispatch(_command);

		Assert.True(result.IsSuccess);
		Assert.Empty(_calls);
	}

	[Fact]
	public async Task The_pipeline_does_not_mark_a_message_as_processed_itself()
	{
		await Dispatch(_command);
		await Dispatch(_command);

		Assert.Equal(new[] { "handled a", "handled a" }, _calls);
	}

	[Fact]
	public async Task If_the_duplicate_check_fails_the_handler_does_not_run()
	{
		var result = await Dispatch(_command, services => services
			.AddSingleton<IProcessedMessages, BrokenProcessedMessages>());

		Assert.Equal(Transient, result.Error);
		Assert.Empty(_calls);
	}

	// Logging and tracing

	[Fact]
	public async Task A_handled_command_is_logged()
	{
		await Dispatch(_command);

		Assert.Equal(new[] { "Handling command: TestCommand", "Handled command: TestCommand" }, _logs.Messages);
	}

	[Fact]
	public async Task A_failed_command_is_logged_as_failed()
	{
		_handle = _ => Result.Failure(Transient);

		await Dispatch(_command);

		Assert.Equal(new[] { "Handling command: TestCommand", "Failed command: TestCommand, busy: Try again later." }, _logs.Messages);
	}

	[Fact]
	public async Task Logs_and_trace_lead_back_to_the_message()
	{
		_handle = _ => Result.Failure(Transient);
		var activities = new List<Activity>();
		using var listener = new ActivityListener
		{
			ShouldListenTo = source => source.Name == CommandTracing.SourceName,
			Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
			ActivityStopped = activities.Add
		};
		ActivitySource.AddActivityListener(listener);

		await Dispatch(_command);

		Assert.Equal($"Message {_command.MessageId}, shipment SH-1042", Assert.Single(_logs.Scopes));
		var activity = Assert.Single(activities);
		Assert.Equal(_command.MessageId, activity.GetTagItem("message.id"));
		Assert.Equal(ActivityStatusCode.Error, activity.Status);
	}

	private async Task<Result> Dispatch<TCommand>(TCommand command, Action<IServiceCollection>? configure = null, CancellationToken cancellation = default)
		where TCommand : ICommand
	{
		using var provider = BuildProvider(configure ?? (_ => { }));
		return await provider.GetRequiredService<ICommandDispatcher>().Dispatch(command, cancellation);
	}

	private ServiceProvider BuildProvider(Action<IServiceCollection> configure)
	{
		var services = new ServiceCollection();
		services.AddLogging(logging => logging.AddProvider(_logs));
		services.AddCommandPipeline();
		services.AddSingleton<IProcessedMessages>(_processedMessages);
		services.AddSingleton<IDeadLetterTopic>(_deadLetters);
		services.AddTransient<ICommandHandler<TestCommand>>(_ => new TestHandler(this));
		configure(services);
		return services.BuildServiceProvider();
	}

	public record TestCommand(Guid MessageId, string ShipmentId, string Name) : ICommand;

	public record UnhandledCommand(Guid MessageId, string ShipmentId) : ICommand;

	private class TestHandler : ICommandHandler<TestCommand>
	{
		private readonly CommandPipelineTests _test;

		public TestHandler(CommandPipelineTests test) => _test = test;

		public Task<Result> Handle(TestCommand command, CancellationToken cancellation)
		{
			cancellation.ThrowIfCancellationRequested();
			_test._calls.Add($"handled {command.Name}");
			return Task.FromResult(_test._handle(command));
		}
	}

	private class RecordingMiddleware : ICommandMiddleware<TestCommand>
	{
		private readonly string _name;
		private readonly List<string> _calls;

		public RecordingMiddleware(string name, List<string> calls) => (_name, _calls) = (name, calls);

		public async Task<Result> Handle(TestCommand command, CancellationToken cancellationToken, Func<TestCommand, CancellationToken, Task<Result>> next)
		{
			_calls.Add($"{_name} in");
			var result = await next(command, cancellationToken);
			_calls.Add($"{_name} out");
			return result;
		}
	}

	private class StoppingMiddleware : ICommandMiddleware<TestCommand>
	{
		public Task<Result> Handle(TestCommand command, CancellationToken cancellationToken, Func<TestCommand, CancellationToken, Task<Result>> next) =>
			Task.FromResult(Result.Failure(Transient));
	}

	private class RenamingMiddleware : ICommandMiddleware<TestCommand>
	{
		public Task<Result> Handle(TestCommand command, CancellationToken cancellationToken, Func<TestCommand, CancellationToken, Task<Result>> next) =>
			next(command with { Name = "renamed" }, cancellationToken);
	}

	private class BrokenDeadLetterTopic : IDeadLetterTopic
	{
		public Task<Result> Send<TCommand>(TCommand command, Error error, CancellationToken cancellation) where TCommand : ICommand =>
			Task.FromResult(Result.Failure(new Error("no-broker", "The broker is down.")));
	}

	private class BrokenProcessedMessages : IProcessedMessages
	{
		public Task<Result<bool>> Contains(string shipmentId, Guid messageId, CancellationToken cancellation) =>
			Task.FromResult(Result<bool>.Failure(Transient));
	}

	private class RecordingLoggerProvider : ILoggerProvider, ILogger
	{
		public List<string> Messages { get; } = new();
		public List<string> Scopes { get; } = new();

		public ILogger CreateLogger(string categoryName) => this;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
			Messages.Add(formatter(state, exception));

		public bool IsEnabled(LogLevel logLevel) => true;

		public IDisposable? BeginScope<TState>(TState state) where TState : notnull
		{
			Scopes.Add(state.ToString()!);
			return null;
		}

		public void Dispose() { }
	}
}
