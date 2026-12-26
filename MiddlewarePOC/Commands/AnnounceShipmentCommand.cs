using Microsoft.Extensions.Logging;

namespace MiddlewarePOC.Commands;

record AnnounceShipmentCommand(Guid MessageId, string ShipmentId, string ContainerNumber);

class AnnounceShipmentCommandHandler : ICommandHandler<AnnounceShipmentCommand>
{
	private readonly ILogger _logger;

	public AnnounceShipmentCommandHandler(ILogger<AnnounceShipmentCommandHandler> logger) => _logger = logger;

	public Task Handle(AnnounceShipmentCommand command, CancellationToken cancellation)
	{
		_logger.LogInformation($"Expecting shipment {command.ShipmentId} in container {command.ContainerNumber}");
		return Task.CompletedTask;
	}
}
