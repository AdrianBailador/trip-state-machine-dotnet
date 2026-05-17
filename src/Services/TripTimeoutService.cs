using Microsoft.EntityFrameworkCore;
using TripStateMachineDotnet.Domain;
using TripStateMachineDotnet.Infrastructure;

namespace TripStateMachineDotnet.Services;

public class TripTimeoutService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TripTimeoutService> _logger;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(60);

    public TripTimeoutService(IServiceScopeFactory scopeFactory, ILogger<TripTimeoutService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Trip timeout service started.");

        using var timer = new PeriodicTimer(CheckInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var events = scope.ServiceProvider.GetRequiredService<IEventBus>();

            var cutoff = DateTimeOffset.UtcNow - RequestTimeout;

            var timedOut = await db.Trips
                .Where(t => t.Status == TripStatus.Requested && t.RequestedAt < cutoff)
                .ToListAsync(stoppingToken);

            foreach (var trip in timedOut)
            {
                try
                {
                    trip.Cancel("No driver found within timeout.", "system");
                    await db.SaveChangesAsync(stoppingToken);

                    foreach (var evt in trip.Events)
                        await events.PublishAsync(evt, stoppingToken);

                    _logger.LogInformation("Trip {TripId} auto-cancelled due to timeout.", trip.Id);
                }
                catch (DbUpdateConcurrencyException)
                {
                    // A driver was assigned just as we tried to cancel — driver wins. That's correct.
                    _logger.LogInformation("Trip {TripId} was assigned during timeout window, skipping cancel.", trip.Id);
                    db.ChangeTracker.Clear();
                }
                catch (InvalidTripTransitionException)
                {
                    // Already transitioned by another process.
                    db.ChangeTracker.Clear();
                }
            }
        }
    }
}
