using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MiddlewarePOC.Messaging.Common;
using MiddlewarePOC.Messaging.Events;

namespace MiddlewarePOC.Messaging;

// dotnet run -- kafka, from the project folder
// Publishes one event of each kind and lets the three consumers handle them.
// Runs against the fake broker built into the Kafka client, so no Kafka is needed.
static class KafkaExample
{
	public static async Task Run()
	{
		var brokerConfig = new ProducerConfig { BootstrapServers = "ignored" };
		brokerConfig.Set("test.mock.num.brokers", "1");
		using var fakeBroker = new ProducerBuilder<string, string>(brokerConfig).Build();
		using var admin = new DependentAdminClientBuilder(fakeBroker.Handle).Build();
		var broker = admin.GetMetadata(TimeSpan.FromSeconds(10)).Brokers.Single();

		using var host = Host.CreateDefaultBuilder()
			.ConfigureServices(services => services.AddYardMessaging($"{broker.Host}:{broker.Port}"))
			.Build();

		var publisher = host.Services.GetRequiredService<IEventPublisher>();
		await publisher.Publish(Topics.ShipmentCreated,
			new ShipmentCreated(Guid.NewGuid(), "SH-1042", "MSKU1234567"), CancellationToken.None);
		await publisher.Publish(Topics.ContainerFullPortOut,
			new ContainerFullPortOut(Guid.NewGuid(), "SH-1042", "MSKU1234567", "Port of Newark"), CancellationToken.None);
		await publisher.Publish(Topics.ContainerFullGateIn,
			new ContainerFullGateIn(Guid.NewGuid(), "SH-1042", "MSKU1234567", "gate 2"), CancellationToken.None);

		await host.StartAsync();
		await Task.Delay(TimeSpan.FromSeconds(10)); // long enough to join the group and handle all three
		await host.StopAsync();
	}
}
