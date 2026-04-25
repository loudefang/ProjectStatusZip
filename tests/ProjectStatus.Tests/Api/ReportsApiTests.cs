using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Data;

namespace ProjectStatus.Tests.Api;

public class ReportsApiTests : IClassFixture<TestAppFactory>
{
    private readonly HttpClient _client;

    public ReportsApiTests(TestAppFactory fx) => _client = fx.CreateClient();

    [Fact]
    public async Task GET_reports_returns_seeded_twelve()
    {
        var resp = await _client.GetFromJsonAsync<PagedResult<ReportListItemDto>>("/api/reports");
        resp!.Total.Should().Be(12);
        resp.Items.Should().Contain(i => i.Code == "RPT-2087");
    }

    [Fact]
    public async Task GET_options_returns_non_empty_lists()
    {
        var resp = await _client.GetFromJsonAsync<OptionsDto>("/api/options");
        resp!.Projects.Should().NotBeEmpty();
        resp.Weeks.Should().NotBeEmpty();
        resp.Statuses.Should().Contain("Draft");
    }

    [Fact]
    public async Task POST_then_PUT_then_GET_round_trips_editor_state()
    {
        var created = await _client.PostAsJsonAsync("/api/reports", new CreateReportDto
        {
            Project = "Implementation Dashboard Rollout",
            Name    = "Impl Rollout - Integration Test",
            Week    = "2026 W16 (04/12/2026 - 04/18/2026)",
        });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = (await created.Content.ReadFromJsonAsync<ReportDto>())!;
        dto.Code.Should().StartWith("RPT-");

        dto.General.Summary = "<p>hello</p>";
        dto.SprintTimesheet.Add(new TimesheetEntryDto { Task = "t", Resource = "r", Hours = 3 });

        var put = await _client.PutAsJsonAsync($"/api/reports/{dto.Code}", dto);
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        var fetched = await _client.GetFromJsonAsync<ReportDto>($"/api/reports/{dto.Code}");
        fetched!.General.Summary.Should().Contain("hello");
        fetched.Overview.TotalHours.Should().Be(3);

        var del = await _client.DeleteAsync($"/api/reports/{dto.Code}");
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var after = await _client.GetAsync($"/api/reports/{dto.Code}");
        after.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task POST_rejects_missing_project_with_400()
    {
        var resp = await _client.PostAsJsonAsync("/api/reports", new CreateReportDto
        {
            Project = "", Name = "x", Week = "w"
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PATCH_status_illegal_transition_returns_400()
    {
        var list = (await _client.GetFromJsonAsync<PagedResult<ReportListItemDto>>("/api/reports"))!;
        var code = list.Items.First(i => i.Status == "Draft").Code;

        var resp = await _client.PatchAsJsonAsync($"/api/reports/{code}/status",
            new ChangeStatusDto { Status = "Approved" });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

public class TestAppFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conn = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conn.Open();
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);
            services.AddDbContext<AppDbContext>(o => o.UseSqlite(_conn));

            // Replace the real Azure AD JwtBearer handler with a test handler so
            // tests can fake roles via the X-Test-Roles header. We register a new
            // "Test" scheme and make it the default; the production "Bearer"
            // scheme is left registered but unused.
            services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = "Test";
                o.DefaultChallengeScheme    = "Test";
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _conn.Dispose();
    }
}
