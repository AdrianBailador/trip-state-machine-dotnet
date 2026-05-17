using TripStateMachineDotnet.Domain;

namespace TripStateMachineDotnet.Tests;

public class TripTransitionTests
{
    [Theory]
    [InlineData(TripStatus.Requested,      TripStatus.DriverAssigned, true)]
    [InlineData(TripStatus.Requested,      TripStatus.Cancelled,      true)]
    [InlineData(TripStatus.Requested,      TripStatus.Completed,      false)]
    [InlineData(TripStatus.DriverAssigned, TripStatus.DriverEnRoute,  true)]
    [InlineData(TripStatus.DriverAssigned, TripStatus.Cancelled,      true)]
    [InlineData(TripStatus.DriverAssigned, TripStatus.Requested,      false)]
    [InlineData(TripStatus.InProgress,     TripStatus.Completed,      true)]
    [InlineData(TripStatus.InProgress,     TripStatus.Cancelled,      true)]
    [InlineData(TripStatus.Completed,      TripStatus.InProgress,     false)]
    [InlineData(TripStatus.Cancelled,      TripStatus.Requested,      false)]
    [InlineData(TripStatus.Cancelled,      TripStatus.DriverAssigned, false)]
    public void IsAllowed_returns_correct_result(TripStatus from, TripStatus to, bool expected)
    {
        Assert.Equal(expected, TripTransitions.IsAllowed(from, to));
    }

    [Fact]
    public void Validate_throws_for_illegal_transition()
    {
        var ex = Assert.Throws<InvalidTripTransitionException>(
            () => TripTransitions.Validate(TripStatus.Completed, TripStatus.Requested));

        Assert.Equal(TripStatus.Completed, ex.From);
        Assert.Equal(TripStatus.Requested, ex.To);
    }
}
