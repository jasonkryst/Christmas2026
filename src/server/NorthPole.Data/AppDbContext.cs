using Microsoft.EntityFrameworkCore;
using NorthPole.Data.Entities;

namespace NorthPole.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<AppSetting> Settings => Set<AppSetting>();
    public DbSet<ContentEntry> Content => Set<ContentEntry>();
    public DbSet<GameRecord> Games => Set<GameRecord>();
    public DbSet<GamePlayerRecord> GamePlayers => Set<GamePlayerRecord>();
    public DbSet<GameRoundRecord> GameRounds => Set<GameRoundRecord>();
    public DbSet<ScoreEventRecord> ScoreEvents => Set<ScoreEventRecord>();
    public DbSet<RoomSnapshotRecord> RoomSnapshots => Set<RoomSnapshotRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AdminUser>(e =>
        {
            e.ToTable("admin_users");
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(64);
        });

        b.Entity<AppSetting>(e =>
        {
            e.ToTable("settings");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(100);
        });

        b.Entity<ContentEntry>(e =>
        {
            e.ToTable("content");
            e.HasIndex(x => new { x.GameType, x.Enabled });
            e.Property(x => x.GameType).HasMaxLength(64);
            e.Property(x => x.Prompt).HasMaxLength(500);
            e.Property(x => x.Answer).HasMaxLength(200);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.Source).HasMaxLength(16);
        });

        b.Entity<GameRecord>(e =>
        {
            e.ToTable("games");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.RoomCode).HasMaxLength(8);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Pace).HasMaxLength(16);
            e.Property(x => x.Edition).HasMaxLength(32);
            e.HasIndex(x => x.StartedAt);
            e.HasMany(x => x.Players).WithOne().HasForeignKey(p => p.GameId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Rounds).WithOne().HasForeignKey(r => r.GameId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GamePlayerRecord>(e =>
        {
            e.ToTable("game_players");
            e.HasIndex(x => new { x.GameId, x.PlayerId }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(32);
            e.Property(x => x.Avatar).HasMaxLength(32);
            e.HasIndex(x => x.ProfileId);
        });

        b.Entity<RoomSnapshotRecord>(e =>
        {
            e.ToTable("room_snapshots");
            e.HasKey(x => x.Code);
            e.Property(x => x.Code).HasMaxLength(8);
            e.Property(x => x.State).HasColumnType("jsonb");
        });

        b.Entity<GameRoundRecord>(e =>
        {
            e.ToTable("game_rounds");
            e.HasIndex(x => new { x.GameId, x.RoundIndex }).IsUnique();
            e.Property(x => x.GameType).HasMaxLength(64);
        });

        b.Entity<ScoreEventRecord>(e =>
        {
            e.ToTable("score_events");
            e.HasIndex(x => x.GameId);
            e.HasOne<GameRecord>().WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.GameType).HasMaxLength(64);
            e.Property(x => x.Reason).HasMaxLength(64);
        });
    }
}
