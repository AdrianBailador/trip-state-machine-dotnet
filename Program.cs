using Microsoft.EntityFrameworkCore;
using TripStateMachineDotnet.Api;
using TripStateMachineDotnet.Infrastructure;
using TripStateMachineDotnet.Services;

var builder = WebApplication.CreateBuilder(args);

// EF Core — In-Memory for the demo. Swap to UseNpgsql / UseSqlServer for production.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("TripStateMachine"));

builder.Services.AddScoped<TripService>();
builder.Services.AddSingleton<IEventBus, LoggingEventBus>();
builder.Services.AddHostedService<TripTimeoutService>();

var app = builder.Build();

app.MapTripEndpoints();

app.Run();

public partial class Program;
