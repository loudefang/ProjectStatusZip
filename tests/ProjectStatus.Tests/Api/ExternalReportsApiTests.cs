using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ProjectStatus.Business.Dtos;

namespace ProjectStatus.Tests.Api;

public class ExternalReportsApiTests : IClassFixture<TestAppFactory>
{
    private readonly HttpClient _client;

    public ExternalReportsApiTests(TestAppFactory fx) => _client = fx.CreateClient();

    private HttpRequestMessage Authed(HttpMethod method, string url, string roles, HttpContent? body = null)
    {
        var req = new HttpRequestMessage(method, url) { Content = body };
        req.Headers.Add(TestAuthHandler.Header, roles);
        return req;
    }

    [Fact]
    public async Task GET_external_without_token_returns_401()
    {
        var resp = await _client.GetAsync("/api/external/reports");
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GET_external_with_read_role_lists_reports()
    {
        var resp = await _client.SendAsync(Authed(HttpMethod.Get, "/api/external/reports", "Reports.Read"));
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await resp.Content.ReadFromJsonAsync<PagedResult<ReportListItemDto>>();
        page!.Total.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task POST_then_PUT_external_round_trips()
    {
        var post = Authed(HttpMethod.Post, "/api/external/reports", "Reports.Write",
            JsonContent.Create(new CreateReportDto
            {
                Project = "Implementation Dashboard Rollout",
                Name    = "External Round-Trip",
                Week    = "2026 W16 (04/12/2026 - 04/18/2026)",
            }));
        var created = await _client.SendAsync(post);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        var dto = (await created.Content.ReadFromJsonAsync<ReportDto>())!;
        dto.General.Summary = "<p>via external</p>";

        var put = Authed(HttpMethod.Put, $"/api/external/reports/{dto.Code}",
            "Reports.Write", JsonContent.Create(dto));
        (await _client.SendAsync(put)).StatusCode.Should().Be(HttpStatusCode.OK);

        var get = Authed(HttpMethod.Get, $"/api/external/reports/{dto.Code}", "Reports.Read");
        var fetched = await (await _client.SendAsync(get)).Content.ReadFromJsonAsync<ReportDto>();
        fetched!.General.Summary.Should().Contain("via external");
    }

    [Fact]
    public async Task DELETE_external_is_not_exposed()
    {
        var resp = await _client.SendAsync(
            Authed(HttpMethod.Delete, "/api/external/reports/RPT-2087", "Reports.Write"));
        resp.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Read_role_cannot_write()
    {
        var post = Authed(HttpMethod.Post, "/api/external/reports", "Reports.Read",
            JsonContent.Create(new CreateReportDto
            {
                Project = "Implementation Dashboard Rollout",
                Name    = "Should Be Forbidden",
                Week    = "2026 W16 (04/12/2026 - 04/18/2026)",
            }));
        (await _client.SendAsync(post)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
