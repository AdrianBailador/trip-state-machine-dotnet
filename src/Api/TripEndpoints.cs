using TripStateMachineDotnet.Domain;
using TripStateMachineDotnet.Infrastructure;
using TripStateMachineDotnet.Services;

namespace TripStateMachineDotnet.Api;

public static class TripEndpoints
{
    public static IEndpointRouteBuilder MapTripEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/trips", async (
            RequestTripDto request,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var trip = Trip.Create(request.RiderId);
            db.Trips.Add(trip);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/trips/{trip.Id}", new { tripId = trip.Id, status = trip.Status.ToString() });
        });

        app.MapGet("/trips/{tripId:guid}", async (
            Guid tripId,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var trip = await db.Trips.FindAsync([tripId], ct);
            return trip is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    trip.Id,
                    trip.RiderId,
                    trip.DriverId,
                    Status = trip.Status.ToString(),
                    trip.FareAmount,
                    trip.RequestedAt,
                    trip.CompletedAt
                });
        });

        app.MapPost("/trips/{tripId:guid}/assign", async (
            Guid tripId,
            AssignDriverDto request,
            TripService service,
            CancellationToken ct) =>
        {
            var result = await service.AssignDriverAsync(tripId, request.DriverId, ct);
            return result.Success ? Results.Ok() : Results.Conflict(new { error = result.Error });
        });

        app.MapPost("/trips/{tripId:guid}/en-route", async (
            Guid tripId,
            TripService service,
            CancellationToken ct) =>
        {
            var result = await service.TransitionAsync(tripId, t => { t.DriverEnRoute(); return Task.CompletedTask; }, ct);
            return result.Success ? Results.Ok() : Results.Conflict(new { error = result.Error });
        });

        app.MapPost("/trips/{tripId:guid}/start", async (
            Guid tripId,
            TripService service,
            CancellationToken ct) =>
        {
            var result = await service.TransitionAsync(tripId, t => { t.Start(); return Task.CompletedTask; }, ct);
            return result.Success ? Results.Ok() : Results.Conflict(new { error = result.Error });
        });

        app.MapPost("/trips/{tripId:guid}/complete", async (
            Guid tripId,
            CompleteTripDto request,
            TripService service,
            CancellationToken ct) =>
        {
            var result = await service.TransitionAsync(tripId, t => { t.Complete(request.FareAmount); return Task.CompletedTask; }, ct);
            return result.Success ? Results.Ok() : Results.Conflict(new { error = result.Error });
        });

        app.MapPost("/trips/{tripId:guid}/cancel", async (
            Guid tripId,
            CancelTripDto request,
            TripService service,
            CancellationToken ct) =>
        {
            var result = await service.TransitionAsync(tripId, t => { t.Cancel(request.Reason, request.CancelledBy); return Task.CompletedTask; }, ct);
            return result.Success ? Results.Ok() : Results.Conflict(new { error = result.Error });
        });

        return app;
    }
}

public record RequestTripDto(Guid RiderId);
public record AssignDriverDto(string DriverId);
public record CompleteTripDto(decimal FareAmount);
public record CancelTripDto(string Reason, string CancelledBy);
