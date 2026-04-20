using Microsoft.EntityFrameworkCore;
using ProjectStatus.Data.Entities;

namespace ProjectStatus.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Report> Reports => Set<Report>();
    public DbSet<Epic> Epics => Set<Epic>();
    public DbSet<Pbi> Pbis => Set<Pbi>();
    public DbSet<TimesheetEntry> TimesheetEntries => Set<TimesheetEntry>();
    public DbSet<WeeklyGroup> WeeklyGroups => Set<WeeklyGroup>();
    public DbSet<WeeklyItem> WeeklyItems => Set<WeeklyItem>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Report>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.Code).IsUnique();
            e.Property(r => r.Status).HasConversion<string>();
            e.HasMany(r => r.Epics).WithOne().HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(r => r.Pbis).WithOne().HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(r => r.TimesheetEntries).WithOne().HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(r => r.WeeklyGroups).WithOne().HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<WeeklyGroup>(e =>
        {
            e.HasMany(g => g.Items).WithOne().HasForeignKey(i => i.GroupId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
