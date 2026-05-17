namespace TripStateMachineDotnet.Domain;

public abstract record TripEvent
{
    public Guid TripId { get; init; }
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}

public record DriverAssigned(string DriverId) : TripEvent;
public record TripStarted : TripEvent;
public record TripCompleted(decimal FareAmount) : TripEvent;
public record TripCancelled(string Reason, string CancelledBy) : TripEvent;
public record PaymentFailed(string Reason) : TripEvent;
