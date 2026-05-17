using TripStateMachineDotnet.Domain;

namespace TripStateMachineDotnet.Tests;

public class TripAggregateTests
{
    [Fact]
    public void Create_produces_Requested_trip()
    {
        var trip = Trip.Create(Guid.NewGuid());

        Assert.Equal(TripStatus.Requested, trip.Status);
        Assert.Null(trip.DriverId);
        Assert.Empty(trip.Events);
    }

    [Fact]
    public void AssignDriver_transitions_and_raises_event()
    {
        var trip = Trip.Create(Guid.NewGuid());

        trip.AssignDriver("driver-001");

        Assert.Equal(TripStatus.DriverAssigned, trip.Status);
        Assert.Equal("driver-001", trip.DriverId);
        var evt = Assert.Single(trip.Events);
        Assert.IsType<DriverAssigned>(evt);
    }

    [Fact]
    public void Complete_sets_FareAmount_and_CompletedAt()
    {
        var trip = Trip.Create(Guid.NewGuid());
        trip.AssignDriver("driver-001");
        trip.DriverEnRoute();
        trip.Start();
        trip.Complete(24.50m);

        Assert.Equal(TripStatus.Completed, trip.Status);
        Assert.Equal(24.50m, trip.FareAmount);
        Assert.NotNull(trip.CompletedAt);

        var completedEvent = trip.Events.OfType<TripCompleted>().Single();
        Assert.Equal(24.50m, completedEvent.FareAmount);
    }

    [Fact]
    public void Illegal_transition_throws_InvalidTripTransitionException()
    {
        var trip = Trip.Create(Guid.NewGuid());

        Assert.Throws<InvalidTripTransitionException>(() => trip.Complete(10m));
    }

    [Fact]
    public void Cancel_raises_TripCancelled_event()
    {
        var trip = Trip.Create(Guid.NewGuid());

        trip.Cancel("Rider cancelled", "rider");

        Assert.Equal(TripStatus.Cancelled, trip.Status);
        var evt = Assert.IsType<TripCancelled>(Assert.Single(trip.Events));
        Assert.Equal("rider", evt.CancelledBy);
    }

    [Fact]
    public void Cancelled_trip_cannot_be_cancelled_again()
    {
        var trip = Trip.Create(Guid.NewGuid());
        trip.Cancel("first", "rider");

        Assert.Throws<InvalidTripTransitionException>(() => trip.Cancel("second", "rider"));
    }

    [Fact]
    public void RowVersion_changes_on_each_transition()
    {
        var trip = Trip.Create(Guid.NewGuid());
        var v1 = trip.RowVersion;

        trip.AssignDriver("driver-001");
        var v2 = trip.RowVersion;

        trip.DriverEnRoute();
        var v3 = trip.RowVersion;

        Assert.NotEqual(v1, v2);
        Assert.NotEqual(v2, v3);
    }
}
