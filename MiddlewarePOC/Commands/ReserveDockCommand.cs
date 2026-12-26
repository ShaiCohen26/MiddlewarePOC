using Microsoft.Extensions.Logging;

namespace MiddlewarePOC.Commands;

record ReserveDockCommand(Guid MessageId, string ShipmentId, string ContainerNumber);

class ReserveDockCommandHandler : ICommandHandler<ReserveDockCommand>
{
	private readonly ILogger _logger;

	public ReserveDockCommandHandler(ILogger<ReserveDockCommandHandler> logger) => _logger = logger;

	public Task Handle(ReserveDockCommand command, CancellationToken cancellation)
	{
		_logger.LogInformation($"Reserving a dock for shipment {command.ShipmentId} in container {command.ContainerNumber}");
		return Task.CompletedTask;
	}
}
