using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripStateMachineDotnet.Domain;

namespace TripStateMachineDotnet.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Trip> Trips { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new TripConfiguration());
    }
}

public class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Ignore(t => t.Events);

        builder.Property(t => t.Status)
            .HasConversion<string>();

        // RowVersion as a concurrency token — EF Core will include it in WHERE on updates.
        // For SQL Server: maps to rowversion. For PostgreSQL: use xmin or a byte[] column.
        // For the in-memory demo we use Guid as a manual concurrency token.
        builder.Property(t => t.RowVersion)
            .IsConcurrencyToken();

        builder.Property(t => t.RiderId).IsRequired();
        // HasPrecision is relational-only — configure on the real DB provider in production
    }
}
