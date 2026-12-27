using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Commands.Common;
using Xunit;

namespace MiddlewarePOC.Tests;

public class CommandPipelineTests
{
	private readonly List<string> _calls = new();

	[Fact]
	public async Task Middlewares_wrap_the_handler_in_registration_order()
	{
		await Dispatch(new TestCommand("a"), services => services
			.AddTransient<ICommandMiddleware<TestCommand>>(_ => new RecordingMiddleware("first", _calls))
			.AddTransient<ICommandMiddleware<TestCommand>>(_ => new RecordingMiddleware("second", _calls)));

		Assert.Equal(new[] { "first in", "second in", "handled a", "second out", "first out" }, _calls);
	}

	[Fact]
	public async Task A_middleware_that_does_not_call_next_stops_the_command()
	{
		await Dispatch(new TestCommand("a"), services => services
			.AddTransient<ICommandMiddleware<TestCommand>, StoppingMiddleware>());

		Assert.Empty(_calls);
	}

	[Fact]
	public async Task A_middleware_can_pass_on_a_changed_command()
	{
		await Dispatch(new TestCommand("a"), services => services
			.AddTransient<ICommandMiddleware<TestCommand>, RenamingMiddleware>());

		Assert.Equal(new[] { "handled renamed" }, _calls);
	}

	[Fact]
	public async Task The_callers_cancellation_token_reaches_the_handler()
	{
		using var source = new CancellationTokenSource();
		source.Cancel();

		await Assert.ThrowsAsync<OperationCanceledException>(() =>
			Dispatch(new TestCommand("a"), _ => { }, source.Token));
	}

	[Fact]
	public async Task A_handler_failure_reaches_the_caller()
	{
		var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
			Dispatch(new FailingCommand(), services => services.AddCommandHandler<FailingCommand, FailingHandler>()));

		Assert.Equal("handler failed", error.Message);
	}

	[Fact]
	public async Task A_command_without_a_handler_throws()
	{
		var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Dispatch(new FailingCommand(), _ => { }));

		Assert.Contains(nameof(ICommandHandler<FailingCommand>), error.Message);
	}

	[Fact]
	public async Task Every_command_is_logged_without_registering_logging_for_it()
	{
		var logs = new RecordingLoggerProvider();

		await Dispatch(new TestCommand("a"), services => services.AddLogging(logging => logging.AddProvider(logs)));

		Assert.Equal(new[] { "Handling command: TestCommand", "Handled command: TestCommand" }, logs.Messages);
	}

	[Fact]
	public async Task A_failed_command_is_not_logged_as_handled()
	{
		var logs = new RecordingLoggerProvider();

		await Assert.ThrowsAsync<InvalidOperationException>(() => Dispatch(new FailingCommand(), services => services
			.AddCommandHandler<FailingCommand, FailingHandler>()
			.AddLogging(logging => logging.AddProvider(logs))));

		Assert.Equal(new[] { "Handling command: FailingCommand" }, logs.Messages);
	}

	private async Task Dispatch<TCommand>(TCommand command, Action<IServiceCollection> configure, CancellationToken cancellation = default)
	{
		var services = new ServiceCollection();
		services.AddLogging();
		services.AddSingleton(_calls);
		services.AddCommandPipeline();
		services.AddCommandHandler<TestCommand, TestHandler>();
		configure(services);

		using var provider = services.BuildServiceProvider();
		await provider.GetRequiredService<ICommandDispatcher>().Dispatch(command, cancellation);
	}

	public record TestCommand(string Name);

	public record FailingCommand;

	private class TestHandler : ICommandHandler<TestCommand>
	{
		private readonly List<string> _calls;

		public TestHandler(List<string> calls) => _calls = calls;

		public Task Handle(TestCommand command, CancellationToken cancellation)
		{
			cancellation.ThrowIfCancellationRequested();
			_calls.Add($"handled {command.Name}");
			return Task.CompletedTask;
		}
	}

	private class FailingHandler : ICommandHandler<FailingCommand>
	{
		public Task Handle(FailingCommand command, CancellationToken cancellation) =>
			throw new InvalidOperationException("handler failed");
	}

	private class RecordingMiddleware : ICommandMiddleware<TestCommand>
	{
		private readonly string _name;
		private readonly List<string> _calls;

		public RecordingMiddleware(string name, List<string> calls) => (_name, _calls) = (name, calls);

		public async Task Handle(TestCommand command, CancellationToken cancellationToken, Func<TestCommand, CancellationToken, Task> next)
		{
			_calls.Add($"{_name} in");
			await next(command, cancellationToken);
			_calls.Add($"{_name} out");
		}
	}

	private class StoppingMiddleware : ICommandMiddleware<TestCommand>
	{
		public Task Handle(TestCommand command, CancellationToken cancellationToken, Func<TestCommand, CancellationToken, Task> next) =>
			Task.CompletedTask;
	}

	private class RenamingMiddleware : ICommandMiddleware<TestCommand>
	{
		public Task Handle(TestCommand command, CancellationToken cancellationToken, Func<TestCommand, CancellationToken, Task> next) =>
			next(command with { Name = "renamed" }, cancellationToken);
	}

	private class RecordingLoggerProvider : ILoggerProvider, ILogger
	{
		public List<string> Messages { get; } = new();

		public ILogger CreateLogger(string categoryName) => this;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
			Messages.Add(formatter(state, exception));

		public bool IsEnabled(LogLevel logLevel) => true;

		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

		public void Dispose() { }
	}
}
