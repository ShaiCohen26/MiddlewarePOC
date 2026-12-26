using Microsoft.Extensions.Logging;

namespace MiddlewarePOC.Commands;

record RecordPortOutCommand(Guid MessageId, string ShipmentId, string ContainerNumber, string Port);

class RecordPortOutCommandHandler : ICommandHandler<RecordPortOutCommand>
{
	private readonly ILogger _logger;

	public RecordPortOutCommandHandler(ILogger<RecordPortOutCommandHandler> logger) => _logger = logger;

	public Task Handle(RecordPortOutCommand command, CancellationToken cancellation)
	{
		_logger.LogInformation($"Shipment {command.ShipmentId} left {command.Port} in container {command.ContainerNumber}");
		return Task.CompletedTask;
	}
}
