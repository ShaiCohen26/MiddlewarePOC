using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using MiddlewarePOC.Commands;
using MiddlewarePOC.Commands.Common;
using MiddlewarePOC.Commands.Middleware;
using MiddlewarePOC.Messaging.Common;
using MiddlewarePOC.Messaging.Consumers;

namespace MiddlewarePOC.Messaging;

static class KafkaRegistration
{
	public static IServiceCollection AddYardMessaging(this IServiceCollection services, string bootstrapServers)
	{
		// One producer for the whole service
		services.AddSingleton<IProducer<string, string>>(_ =>
			new ProducerBuilder<string, string>(new ProducerConfig
			{
				BootstrapServers = bootstrapServers,
				EnableIdempotence = true // the producer's own retries can't duplicate or reorder messages
			}).Build());
		services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

		// One line per consumer. The host starts them all.
		services.AddSingleton(new ConsumerConfig
		{
			BootstrapServers = bootstrapServers,
			GroupId = "yard-service",
			EnableAutoCommit = false,
			AutoOffsetReset = AutoOffsetReset.Earliest
		});
		services.AddHostedService<ShipmentCreatedConsumer>();      // integration event
		services.AddHostedService<ContainerFullPortOutConsumer>(); // integration event
		services.AddHostedService<ContainerFullGateInConsumer>();  // domain event

		// The existing pipeline, registered per command as in Program.cs
		services.AddTransient<ICommandDispatcher, CommandDispatcher>();
		services.AddTransient<ICommandHandler<AnnounceShipmentCommand>, AnnounceShipmentCommandHandler>();
		services.AddTransient<ICommandHandler<RecordPortOutCommand>, RecordPortOutCommandHandler>();
		services.AddTransient<ICommandHandler<ReserveDockCommand>, ReserveDockCommandHandler>();
		services.AddTransient<ICommandMiddleware<AnnounceShipmentCommand>, LoggingCommandMiddleware<AnnounceShipmentCommand>>();
		services.AddTransient<ICommandMiddleware<RecordPortOutCommand>, LoggingCommandMiddleware<RecordPortOutCommand>>();
		services.AddTransient<ICommandMiddleware<ReserveDockCommand>, LoggingCommandMiddleware<ReserveDockCommand>>();

		return services;
	}
}
