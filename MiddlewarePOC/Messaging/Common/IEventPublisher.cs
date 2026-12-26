namespace MiddlewarePOC.Messaging.Common;

interface IEventPublisher
{
	Task Publish<TEvent>(string topic, TEvent @event, CancellationToken cancellation) where TEvent : IEvent;
}
