using Microsoft.EntityFrameworkCore;
using MuseumApp.Domain.Entity;

namespace MuseumApp.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public async Task EnsureSeedDataAsync()
    {
        if (Database.IsRelational())
        {
            await Database.EnsureCreatedAsync();
        }

        await DataSeeder.SeedData(this);
    }

    public DbSet<Exhibit> Exhibits { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<QueryLog> QueryLogs { get; set; }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker
            .Entries()
            .Where(e =>
                (e.Entity is Exhibit && (e.State == EntityState.Added || e.State == EntityState.Modified)) ||
                (e.Entity is Event && (e.State == EntityState.Added || e.State == EntityState.Modified)) ||
                (e.Entity is Category && (e.State == EntityState.Added || e.State == EntityState.Modified)) ||
                (e.Entity is User && (e.State == EntityState.Added || e.State == EntityState.Modified)));

        foreach (var entityEntry in entries)
        {
            if (entityEntry.State == EntityState.Added)
            {
                switch (entityEntry.Entity)
                {
                    case Exhibit exhibit:
                        exhibit.CreatedAt = DateTime.UtcNow;
                        break;
                    case Event @event:
                        @event.CreatedAt = DateTime.UtcNow;
                        break;
                    case Category category:
                        category.CreatedAt = DateTime.UtcNow;
                        break;
                    case User user:
                        user.CreatedAt = DateTime.UtcNow;
                        break;
                }
            }

            switch (entityEntry.Entity)
            {
                case Exhibit exhibit:
                    exhibit.UpdatedAt = DateTime.UtcNow;
                    break;
                case Event @event:
                    @event.UpdatedAt = DateTime.UtcNow;
                    break;
                case Category category:
                    category.UpdatedAt = DateTime.UtcNow;
                    break;
                case User user:
                    user.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Exhibit configuration
        modelBuilder.Entity<Exhibit>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Description)
                .IsRequired();

            entity.Property(e => e.Period)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Category)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500);

            entity.Property(e => e.Year)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Location)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Price)
                .HasColumnType("decimal(10,2)");

            entity.Property(e => e.Rating)
                .HasColumnType("decimal(3,2)");

            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.Period);
                                  entity.HasIndex(e => e.Available);
        });

        // Event configuration
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Description)
                .IsRequired();

            entity.Property(e => e.EventTime)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Location)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Type)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Price)
                .HasColumnType("decimal(10,2)");

            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500);

            entity.HasIndex(e => e.EventDate);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.IsActive);
        });

        // Category configuration
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Icon)
                .HasMaxLength(200);

            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.DisplayOrder);
            entity.HasIndex(e => e.IsActive);
        });

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(e => e.Username)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(50);

            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Username).IsUnique();
        });

        // QueryLog configuration
        modelBuilder.Entity<QueryLog>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.QueryType)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.QueryText)
                .IsRequired();

            entity.Property(e => e.TableName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.GroupByField)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.UserAgent)
                .HasMaxLength(500);

            entity.Property(e => e.IpAddress)
                .HasMaxLength(45);

            entity.HasIndex(e => e.QueryType);
            entity.HasIndex(e => e.TableName);
            entity.HasIndex(e => e.ExecutedAt);
            entity.HasIndex(e => e.GroupByField);
        });

        base.OnModelCreating(modelBuilder);
    }
}
