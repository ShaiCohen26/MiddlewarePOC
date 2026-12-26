using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Messaging.Common;

namespace MiddlewarePOC.Messaging;

// The loop every consumer shares: poll, deserialize, dispatch a command, commit.
// A concrete consumer only names its topic and turns its event into a command.
abstract class KafkaConsumer<TEvent, TCommand> : BackgroundService where TEvent : IEvent
{
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

	private readonly ConsumerConfig _config;
	private readonly IServiceScopeFactory _scopes;
	private readonly ILogger _logger;

	protected KafkaConsumer(ConsumerConfig config, IServiceScopeFactory scopes, ILogger logger)
	{
		// Auto-commit could mark a message as done before its command has finished.
		if (config.EnableAutoCommit != false)
			throw new ArgumentException("EnableAutoCommit must be false.", nameof(config));

		_config = config;
		_scopes = scopes;
		_logger = logger;
	}

	protected abstract string Topic { get; }

	protected abstract TCommand ToCommand(TEvent @event);

	// Consume() blocks its thread, so the loop gets its own and the host can finish starting.
	protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
		Task.Run(() => Poll(stoppingToken), stoppingToken);

	private async Task Poll(CancellationToken cancellation)
	{
		using var consumer = new ConsumerBuilder<string, string>(_config).Build();
		consumer.Subscribe(Topic);

		try
		{
			while (!cancellation.IsCancellationRequested)
			{
				ConsumeResult<string, string>? result = null;
				try
				{
					result = consumer.Consume(cancellation);
					await Process(result.Message.Value, cancellation);
					consumer.Commit(result); // only after the command succeeded
				}
				catch (Exception ex) when (!cancellation.IsCancellationRequested)
				{
					_logger.LogError(ex, "{Topic}: {Position} failed, trying again", Topic, result?.TopicPartitionOffset);

					// Go back to the failed message. Without this, the next commit would skip it.
					// There is no dead-letter topic here, so a message that never succeeds blocks its partition.
					if (result is not null && consumer.Assignment.Contains(result.TopicPartition))
						consumer.Seek(result.TopicPartitionOffset);

					await Task.Delay(RetryDelay, cancellation);
				}
			}
		}
		finally
		{
			consumer.Close(); // leaves the group, so another instance takes over right away
		}
	}

	private async Task Process(string payload, CancellationToken cancellation)
	{
		var @event = JsonSerializer.Deserialize<TEvent>(payload)
			?? throw new JsonException($"Empty {typeof(TEvent).Name}");

		// Consumers live as long as the app, so each message gets its own scope.
		using var scope = _scopes.CreateScope();
		var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();

		// Same pipeline as before: the middlewares, then the handler.
		await dispatcher.Dispatch(ToCommand(@event), cancellation);
	}
}
