using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Piccino.Models;

namespace Piccino.Data;

public class PiccinoDbContext(DbContextOptions<PiccinoDbContext> options) : DbContext(options)
{
    public DbSet<ShortLink> ShortLinks => Set<ShortLink>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<DailyClicks> DailyClicks => Set<DailyClicks>();
    public DbSet<LinkGroup> Groups => Set<LinkGroup>();

    public async Task<bool> IsNameUsedAsync(string name, int linkId = 0, int groupId = 0) =>
        await ShortLinks.AnyAsync(l => l.Id != linkId && l.Code == name)
        || await Groups.AnyAsync(g => g.Id != groupId && g.Name == name);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShortLink>(link =>
        {
            link.Property(l => l.Code).HasMaxLength(30).UseCollation("NOCASE");
            link.HasIndex(l => l.Code).IsUnique();
            link.Property(l => l.TargetUrl).HasMaxLength(2048);
            link.Property(l => l.Title).HasMaxLength(200);
            link.HasOne(l => l.Tag).WithMany().OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Tag>(tag =>
        {
            tag.Property(t => t.Name).HasMaxLength(30).UseCollation("NOCASE");
            tag.HasIndex(t => t.Name).IsUnique();
            tag.Property(t => t.Color).HasMaxLength(10).HasConversion<string>();
        });

        modelBuilder.Entity<LinkGroup>(group =>
        {
            group.Property(g => g.Name).HasMaxLength(30).UseCollation("NOCASE");
            group.HasIndex(g => g.Name).IsUnique();
            group.HasMany(g => g.Links).WithMany().UsingEntity("GroupLinks");
        });

        modelBuilder.Entity<DailyClicks>().HasKey(c => new { c.ShortLinkId, c.Date });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
