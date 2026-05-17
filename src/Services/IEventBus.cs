using TripStateMachineDotnet.Domain;

namespace TripStateMachineDotnet.Services;

public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : TripEvent;
}

public class LoggingEventBus : IEventBus
{
    private readonly ILogger<LoggingEventBus> _logger;

    public LoggingEventBus(ILogger<LoggingEventBus> logger) => _logger = logger;

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : TripEvent
    {
        _logger.LogInformation("Event published: {EventType} for trip {TripId}", typeof(TEvent).Name, @event.TripId);
        return Task.CompletedTask;
    }
}
