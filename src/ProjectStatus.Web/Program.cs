using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Services;
using ProjectStatus.Business.Tools;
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

// Chat / Text-to-SQL
builder.Services.Configure<ChatOptions>(builder.Configuration.GetSection("Anthropic"));
builder.Services.AddHttpClient("anthropic", c =>
    c.BaseAddress = new Uri("https://api.anthropic.com"));
builder.Services.AddHttpClient("internal", c =>
    c.BaseAddress = new Uri(
        builder.Configuration["Kestrel:Endpoints:Http:Url"] ?? "http://localhost:5104"));
builder.Services.AddScoped<IChatTool, ExecuteSqlTool>();
builder.Services.AddScoped<IChatTool, ReportActionTool>();
builder.Services.AddScoped<IChatService, ChatService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("reports.read", p => p.RequireRole("Reports.Read", "Reports.Write"))
    .AddPolicy("reports.write", p => p.RequireRole("Reports.Write"));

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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Expose Program so WebApplicationFactory<Program> can bootstrap in tests.
public partial class Program { }
