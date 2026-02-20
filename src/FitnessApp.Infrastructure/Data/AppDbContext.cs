using FitnessApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<StravaToken> StravaTokens => Set<StravaToken>();
    public DbSet<Workout> Workouts => Set<Workout>();
    public DbSet<WorkoutSummary> WorkoutSummaries => Set<WorkoutSummary>();
    public DbSet<ActivityPoint> ActivityPoints => Set<ActivityPoint>();
    public DbSet<HeartRatePoint> HeartRatePoints => Set<HeartRatePoint>();
    public DbSet<DiscordChannelMapping> DiscordChannelMappings => Set<DiscordChannelMapping>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.DiscordId).IsUnique().HasFilter("\"DiscordId\" IS NOT NULL");
            e.HasIndex(u => u.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");
        });

        // StravaToken
        modelBuilder.Entity<StravaToken>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasOne(t => t.User)
                .WithMany(u => u.StravaTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Workout
        modelBuilder.Entity<Workout>(e =>
        {
            e.HasKey(w => w.Id);
            e.HasIndex(w => w.ExternalId).IsUnique().HasFilter("\"ExternalId\" IS NOT NULL");
            e.HasIndex(w => new { w.UserId, w.StartDate });
            e.HasIndex(w => w.Category);
            e.Property(w => w.ActivityType).HasMaxLength(100);
            e.HasOne(w => w.User)
                .WithMany(u => u.Workouts)
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // WorkoutSummary — 1:0..1 with Workout
        modelBuilder.Entity<WorkoutSummary>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => s.WorkoutId).IsUnique();
            e.HasOne(s => s.Workout)
                .WithOne(w => w.Summary)
                .HasForeignKey<WorkoutSummary>(s => s.WorkoutId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ActivityPoint
        modelBuilder.Entity<ActivityPoint>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.WorkoutId);
            e.HasOne(p => p.Workout)
                .WithMany(w => w.ActivityPoints)
                .HasForeignKey(p => p.WorkoutId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // HeartRatePoint
        modelBuilder.Entity<HeartRatePoint>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.WorkoutId);
            e.HasOne(p => p.Workout)
                .WithMany(w => w.HeartRatePoints)
                .HasForeignKey(p => p.WorkoutId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // DiscordChannelMapping
        modelBuilder.Entity<DiscordChannelMapping>(e =>
        {
            e.HasKey(m => m.Id);
            e.HasIndex(m => new { m.UserId, m.GuildId, m.ChannelId }).IsUnique();
            e.HasOne(m => m.User)
                .WithMany(u => u.DiscordChannelMappings)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
