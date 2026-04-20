using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProjectStatus.Data;

namespace ProjectStatus.Tests.Services;

public sealed class SqliteFixture : IDisposable
{
    public SqliteConnection Connection { get; }
    public DbContextOptions<AppDbContext> Options { get; }

    public SqliteFixture()
    {
        Connection = new SqliteConnection("Data Source=:memory:");
        Connection.Open();
        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(Connection)
            .Options;
        using var ctx = new AppDbContext(Options);
        ctx.Database.EnsureCreated();
    }

    // Each test expects a clean DB. Reports cascades to every child table,
    // so a single DELETE resets the full graph.
    public AppDbContext NewContext()
    {
        using (var scrub = new AppDbContext(Options))
        {
            scrub.Reports.RemoveRange(scrub.Reports);
            scrub.SaveChanges();
        }
        return new AppDbContext(Options);
    }

    public void Dispose() => Connection.Dispose();
}
