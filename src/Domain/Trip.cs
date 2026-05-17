namespace TripStateMachineDotnet.Domain;

public class Trip
{
    public Guid Id { get; private set; }
    public string RiderId { get; private set; } = string.Empty;
    public string? DriverId { get; private set; }
    public TripStatus Status { get; private set; }
    public decimal? FareAmount { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public Guid RowVersion { get; private set; }

    private readonly List<TripEvent> _events = [];
    public IReadOnlyList<TripEvent> Events => _events.AsReadOnly();

    private Trip() { }

    public static Trip Create(Guid riderId)
    {
        return new Trip
        {
            Id = Guid.NewGuid(),
            RiderId = riderId.ToString(),
            Status = TripStatus.Requested,
            RequestedAt = DateTimeOffset.UtcNow,
            RowVersion = Guid.NewGuid()
        };
    }

    public void AssignDriver(string driverId)
    {
        TripTransitions.Validate(Status, TripStatus.DriverAssigned);
        DriverId = driverId;
        Status = TripStatus.DriverAssigned;
        RowVersion = Guid.NewGuid();
        _events.Add(new DriverAssigned(driverId) { TripId = Id });
    }

    public void DriverEnRoute()
    {
        TripTransitions.Validate(Status, TripStatus.DriverEnRoute);
        Status = TripStatus.DriverEnRoute;
        RowVersion = Guid.NewGuid();
    }

    public void Start()
    {
        TripTransitions.Validate(Status, TripStatus.InProgress);
        Status = TripStatus.InProgress;
        RowVersion = Guid.NewGuid();
        _events.Add(new TripStarted { TripId = Id });
    }

    public void Complete(decimal fareAmount)
    {
        TripTransitions.Validate(Status, TripStatus.Completed);
        Status = TripStatus.Completed;
        FareAmount = fareAmount;
        CompletedAt = DateTimeOffset.UtcNow;
        RowVersion = Guid.NewGuid();
        _events.Add(new TripCompleted(fareAmount) { TripId = Id });
    }

    public void FailPayment(string reason)
    {
        TripTransitions.Validate(Status, TripStatus.PaymentFailed);
        Status = TripStatus.PaymentFailed;
        RowVersion = Guid.NewGuid();
        _events.Add(new PaymentFailed(reason) { TripId = Id });
    }

    public void Cancel(string reason, string cancelledBy)
    {
        TripTransitions.Validate(Status, TripStatus.Cancelled);
        Status = TripStatus.Cancelled;
        RowVersion = Guid.NewGuid();
        _events.Add(new TripCancelled(reason, cancelledBy) { TripId = Id });
    }
}
