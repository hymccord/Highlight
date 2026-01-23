using Highlighter.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Highlighter.Domain;

public class HighlighterDbContext(DbContextOptions<HighlighterDbContext> options) : DbContext(options)
{
    public DbSet<UserGuildWord> Words { get; set; }
    public DbSet<UserSetting> Settings { get; set; }
    public DbSet<UserEventTimer> Timers { get; set; }
    public DbSet<Highlight> Highlights { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserGuildWord>()
            .HasKey(w => new { w.UserId, w.GuildId, w.Word });

        modelBuilder.Entity<UserSetting>()
            .HasKey(s => s.UserId);

        modelBuilder.Entity<UserEventTimer>(e =>
        {
            e.Property(t => t.Extra)
                .HasColumnType("jsonb");

            e.Property(t => t.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<Highlight>()
            .HasKey(h => new { h.GuildId, h.ChannelId, h.MessageId, h.UserId });
    }
}
