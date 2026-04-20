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

    public AppDbContext NewContext() => new(Options);
    public void Dispose() => Connection.Dispose();
}
