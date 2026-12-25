using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Piccino.Data;
using Piccino.Models;

namespace Piccino.Tests;

public class MigrationTests
{
    [Fact]
    public async Task Converts_saved_tag_colors_and_keeps_links()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new PiccinoDbContext(
            new DbContextOptionsBuilder<PiccinoDbContext>().UseSqlite(connection).Options);
        await db.GetService<IMigrator>().MigrateAsync("AddTagColor");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Tags (Id, Name, Color) VALUES (1, 'travel', 'Yellow'), (2, 'urgent', 'Red'), (3, 'work', 'Blue');
            INSERT INTO ShortLinks (Code, TargetUrl, Title, CreatedAt, ClickCount, TagId)
            VALUES ('trains', 'https://example.com', 'Timetable', '2026-12-24 10:00:00', 7, 1);
            """);

        await db.Database.MigrateAsync();

        var colors = await db.Tags.OrderBy(t => t.Id).Select(t => t.Color).ToListAsync();
        Assert.Equal([TagColor.Orange, TagColor.Pink, TagColor.Blue], colors);
        var link = await db.ShortLinks.Include(l => l.Tag).SingleAsync();
        Assert.Equal(("trains", 7, "travel"), (link.Code, link.ClickCount, link.Tag!.Name));
    }
}
