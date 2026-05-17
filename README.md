# Trip State Machine in .NET

Companion repo for the article *[State Machines in .NET: Modelling Uber's Trip Lifecycle with EF Core](https://adrianbailador.github.io/blog/59-trip-state-machine-dotnet/)*.

Part 2 of the [Uber-like System Design in .NET](https://adrianbailador.github.io/series) series.

## What's inside

- **`TripTransitions`** — static dictionary of valid state transitions; `Validate` throws, `IsAllowed` returns bool
- **`Trip` aggregate** — private setters, enforced transitions, domain events, `RowVersion` concurrency token
- **`TripService`** — optimistic concurrency retry loop with `DbUpdateConcurrencyException` handling
- **`TripTimeoutService`** — `BackgroundService` auto-cancelling stale `Requested` trips via `PeriodicTimer`
- **EF Core In-Memory** — zero-setup demo; swap to `UseNpgsql` / `UseSqlServer` for production
- **Full lifecycle endpoints** — request, assign, en-route, start, complete, cancel

## Run it

```bash
dotnet run
```

Walk through the full trip lifecycle using the included `.http` file, or with curl:

```bash
# 1. Request a trip
curl -s -X POST http://localhost:5082/trips \
  -H "Content-Type: application/json" \
  -d '{"riderId":"00000000-0000-0000-0000-000000000001"}' | tee /tmp/trip.json

# 2. Assign a driver (replace <tripId>)
TRIP_ID=$(cat /tmp/trip.json | grep -o '"tripId":"[^"]*"' | cut -d'"' -f4)
curl -X POST http://localhost:5082/trips/$TRIP_ID/assign \
  -H "Content-Type: application/json" \
  -d '{"driverId":"driver-001"}'

# 3-5. Progress through lifecycle
curl -X POST http://localhost:5082/trips/$TRIP_ID/en-route
curl -X POST http://localhost:5082/trips/$TRIP_ID/start
curl -X POST http://localhost:5082/trips/$TRIP_ID/complete \
  -H "Content-Type: application/json" -d '{"fareAmount":14.50}'

# Get final state
curl http://localhost:5082/trips/$TRIP_ID
```

Try an illegal transition — you'll get a `409 Conflict`:
```bash
curl -X POST http://localhost:5082/trips/$TRIP_ID/complete \
  -H "Content-Type: application/json" -d '{"fareAmount":14.50}'
# → {"error":"Cannot transition trip from Completed to Completed."}
```

## Run the tests

```bash
dotnet test tests/TripStateMachineDotnet.Tests/
```

16 tests covering:
- All allowed and blocked transitions
- Aggregate invariants (FareAmount only set on Complete, etc.)
- RowVersion changes on each transition
- TripService retry logic and concurrency handling

## Swap to a real database

In `Program.cs`, replace:
```csharp
options.UseInMemoryDatabase("TripStateMachine")
```
with:
```csharp
// PostgreSQL
options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"));

// SQL Server
options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
```

For PostgreSQL, the `RowVersion` property should use `xmin` — update `TripConfiguration`:
```csharp
builder.Property(t => t.RowVersion).HasColumnName("xmin").HasColumnType("xid").IsConcurrencyToken();
```

## License

MIT
