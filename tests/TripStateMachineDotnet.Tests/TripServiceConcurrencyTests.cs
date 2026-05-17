using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using TripStateMachineDotnet.Domain;
using TripStateMachineDotnet.Infrastructure;
using TripStateMachineDotnet.Services;

namespace TripStateMachineDotnet.Tests;

public class TripServiceConcurrencyTests
{
    private static AppDbContext CreateDb(string name)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(name));
        var sp = services.BuildServiceProvider();
        var ctx = sp.GetRequiredService<AppDbContext>();
        return ctx;
    }

    [Fact]
    public async Task AssignDriver_succeeds_on_valid_trip()
    {
        var db = CreateDb(nameof(AssignDriver_succeeds_on_valid_trip));
        var events = Substitute.For<IEventBus>();
        var service = new TripService(db, events);

        var trip = Trip.Create(Guid.NewGuid());
        db.Trips.Add(trip);
        await db.SaveChangesAsync();

        var result = await service.AssignDriverAsync(trip.Id, "driver-001");

        Assert.True(result.Success);
        var saved = await db.Trips.FindAsync(trip.Id);
        Assert.Equal(TripStatus.DriverAssigned, saved!.Status);
        await events.Received(1).PublishAsync(Arg.Any<DriverAssigned>());
    }

    [Fact]
    public async Task AssignDriver_fails_gracefully_on_cancelled_trip()
    {
        var db = CreateDb(nameof(AssignDriver_fails_gracefully_on_cancelled_trip));
        var service = new TripService(db, Substitute.For<IEventBus>());

        var trip = Trip.Create(Guid.NewGuid());
        trip.Cancel("test", "rider");
        db.Trips.Add(trip);
        await db.SaveChangesAsync();

        var result = await service.AssignDriverAsync(trip.Id, "driver-001");

        Assert.False(result.Success);
        Assert.Contains("cancelled", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AssignDriver_returns_fail_for_nonexistent_trip()
    {
        var db = CreateDb(nameof(AssignDriver_returns_fail_for_nonexistent_trip));
        var service = new TripService(db, Substitute.For<IEventBus>());

        var result = await service.AssignDriverAsync(Guid.NewGuid(), "driver-001");

        Assert.False(result.Success);
        Assert.Contains("not found", result.Error, StringComparison.OrdinalIgnoreCase);
    }
}
