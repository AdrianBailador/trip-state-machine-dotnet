using Microsoft.EntityFrameworkCore;
using TripStateMachineDotnet.Domain;
using TripStateMachineDotnet.Infrastructure;

namespace TripStateMachineDotnet.Services;

public class TripService
{
    private readonly AppDbContext _db;
    private readonly IEventBus _events;

    public TripService(AppDbContext db, IEventBus events)
    {
        _db = db;
        _events = events;
    }

    public async Task<Result> AssignDriverAsync(
        Guid tripId,
        string driverId,
        CancellationToken ct = default)
    {
        const int maxRetries = 3;

        for (var attempt = 0; attempt < maxRetries; attempt++)
        {
            var trip = await _db.Trips.FindAsync([tripId], ct);

            if (trip is null)
                return Result.Fail("Trip not found.");

            if (trip.Status == TripStatus.Cancelled)
                return Result.Fail("Trip was already cancelled.");

            if (!TripTransitions.IsAllowed(trip.Status, TripStatus.DriverAssigned))
                return Result.Fail($"Cannot assign driver to a trip in status {trip.Status}.");

            try
            {
                trip.AssignDriver(driverId);
                await _db.SaveChangesAsync(ct);

                foreach (var evt in trip.Events)
                    await _events.PublishAsync(evt, ct);

                return Result.Ok();
            }
            catch (InvalidTripTransitionException ex)
            {
                return Result.Fail(ex.Message);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (attempt == maxRetries - 1)
                    return Result.Fail("Trip is being modified concurrently. Please retry.");

                // Detach stale entry so next FindAsync fetches fresh state
                _db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(50 * (attempt + 1)), ct);
            }
        }

        return Result.Fail("Failed to assign driver after retries.");
    }

    public async Task<Result> TransitionAsync(
        Guid tripId,
        Func<Trip, Task> transition,
        CancellationToken ct = default)
    {
        var trip = await _db.Trips.FindAsync([tripId], ct);
        if (trip is null) return Result.Fail("Trip not found.");

        try
        {
            await transition(trip);
            await _db.SaveChangesAsync(ct);

            foreach (var evt in trip.Events)
                await _events.PublishAsync(evt, ct);

            return Result.Ok();
        }
        catch (InvalidTripTransitionException ex)
        {
            return Result.Fail(ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail("Trip was modified concurrently. Please reload and retry.");
        }
    }
}
