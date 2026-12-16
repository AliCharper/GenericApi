using GenericApi.Application.Metadata;
using GenericApi.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GenericApi.Infrastructure.Persistence;

/// <summary>
/// Has no DbSet properties: the model is built from the <see cref="EntityRegistry"/>,
/// so a new entity class becomes a table without touching this file.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, EntityRegistry registry, TimeProvider clock)
    : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<decimal>().HavePrecision(18, 2);
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    /// <summary>All dates are stored as UTC; SQL Server drops the kind, so it is put back on read.</summary>
    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var meta in registry.Entities)
        {
            var entity = modelBuilder.Entity(meta.Type);

            foreach (var field in meta.Fields)
            {
                if (field.UnderlyingType.IsEnum)
                    entity.Property(field.Name).HasConversion<string>().HasMaxLength(50);

                if (field.IsUnique)
                    entity.HasIndex(field.Name).IsUnique();
            }
        }

        // Deleting a row never silently deletes the rows that point to it.
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;

        // ...except [Children]: they belong to their parent and go with it.
        foreach (var meta in registry.Entities)
        {
            foreach (var children in meta.Children)
            {
                modelBuilder.Entity(meta.Type)
                    .HasMany(children.TargetType, children.Name)
                    .WithOne(children.InverseName)
                    .HasForeignKey(children.ForeignKey!.Name)
                    .OnDelete(DeleteBehavior.Cascade);
            }
        }
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
