using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Services;
using ProjectStatus.Business.Validation;
using ProjectStatus.Data;
using ProjectStatus.Data.Repositories;
using ProjectStatus.Data.Seed;
using ProjectStatus.Web.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        o.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IOptionsService, OptionsService>();

builder.Services.AddScoped<IValidator<CreateReportDto>, CreateReportValidator>();
builder.Services.AddScoped<IValidator<ReportDto>, ReportValidator>();

var app = builder.Build();

// Run migrations + seed on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SeedData.EnsureSeeded(db);
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();

// Expose Program so WebApplicationFactory<Program> can bootstrap in tests.
public partial class Program { }
