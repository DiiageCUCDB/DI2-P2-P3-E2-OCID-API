using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OCID.Api.Controllers;
using OCID.Api.Tests.Fakes;
using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Applications;

namespace OCID.Api.Tests.Applications;

/// <summary>
/// Routage réel de <c>/api/applications</c> (verbe <c>QUERY</c>, binding, validation automatique, en-têtes) sur un
/// Kestrel local, avec des services factices.
/// </summary>
public sealed class ApplicationsEndpointTests : IAsyncLifetime
{
    private static readonly HttpMethod Query = new("QUERY");

    private readonly FakeApplicationService _applications = new();
    private readonly SpyLogService _log = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        builder.Services.AddControllers().AddApplicationPart(typeof(ApplicationsController).Assembly);
        builder.Services.AddSingleton<IApplicationService>(_applications);
        builder.Services.AddSingleton<ILogService>(_log);

        _app = builder.Build();
        _app.MapControllers();
        await _app.StartAsync();

        var address = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.First();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    // ---------- QUERY /api/applications ----------

    [Fact]
    public async Task Query_WithBody_ReturnsPagedResult_AndPassesFilterToService()
    {
        var request = new HttpRequestMessage(Query, "/api/applications")
        {
            Content = JsonContent.Create(new { q = "crm", skip = 3, take = 7 }),
        };

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<Paged<ApplicationDto>>();
        Assert.Equal("CRM", page!.Items[0].Name);
        Assert.Equal("crm", _applications.LastQuery!.Q);
        Assert.Equal(3, _applications.LastQuery.Skip);
        Assert.Equal(7, _applications.LastQuery.Take);
    }

    [Fact]
    public async Task Query_WithoutBody_UsesDefaults()
    {
        var response = await _client.SendAsync(new HttpRequestMessage(Query, "/api/applications"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(PageQuery.DefaultTake, _applications.LastQuery!.Take);
    }

    [Fact]
    public async Task Get_OnTheCollection_IsNotAllowed()
    {
        var response = await _client.GetAsync("/api/applications");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    // ---------- GET /api/applications/{id} ----------

    [Fact]
    public async Task GetById_ReturnsApplication_WithoutAnySecretField()
    {
        var response = await _client.GetAsync($"/api/applications/{FakeApplicationService.Sample.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"clientId\"", json);
        Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetById_Returns404_WhenIdIsNotAGuid()
    {
        var response = await _client.GetAsync("/api/applications/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(_applications.LastId);
    }

    // ---------- POST /api/applications ----------

    [Fact]
    public async Task Post_Returns201_WithLocation_SecretOnce_AndNoStore()
    {
        var response = await _client.PostAsJsonAsync("/api/applications", new
        {
            name = "CRM",
            isConfidential = true,
            isFirstParty = true,
            redirectUris = new[] { "https://crm.example/callback" },
            scopes = new[] { "openid" },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith($"/api/applications/{FakeApplicationService.Sample.Id}", response.Headers.Location!.ToString());
        Assert.True(response.Headers.CacheControl!.NoStore);

        var body = await response.Content.ReadFromJsonAsync<ApplicationCredentialsDto>();
        Assert.Equal("s3cr3t-shown-once", body!.ClientSecret);
        Assert.Equal(FakeApplicationService.Sample.ClientId, body.Application.ClientId);

        var sent = _applications.LastCreate!;
        Assert.Equal("CRM", sent.Name);
        Assert.True(sent.IsConfidential);
        Assert.True(sent.IsFirstParty);
        Assert.Equal(new[] { "https://crm.example/callback" }, sent.RedirectUris!.ToArray());
        Assert.Equal(new[] { "openid" }, sent.Scopes!.ToArray());
        Assert.Equal(new[] { "application.created" }, _log.Events.ToArray());
    }

    [Fact]
    public async Task Post_WithMissingOrTooLongName_Returns400_WithoutCallingTheService()
    {
        var missing = await _client.PostAsJsonAsync("/api/applications", new { isConfidential = true });
        var tooLong = await _client.PostAsJsonAsync("/api/applications", new { name = new string('n', 201) });

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Null(_applications.LastCreate);
    }

    [Fact]
    public async Task Post_Returns400_WhenServiceRejectsTheRequest()
    {
        _applications.CreateResult = ServiceResult<ApplicationCredentialsDto>.Invalid("Invalid redirect URI(s)");

        var response = await _client.PostAsJsonAsync("/api/applications", new { name = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_log.Events);
    }

    // ---------- PUT /api/applications/{id} ----------

    [Fact]
    public async Task Put_ReplacesApplication()
    {
        var id = Guid.NewGuid();

        var response = await _client.PutAsJsonAsync($"/api/applications/{id}", new
        {
            name = "CRM v2",
            redirectUris = new[] { "https://crm.example/cb2" },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, _applications.LastId);
        Assert.Equal("CRM v2", _applications.LastUpdate!.Name);
        Assert.Equal(new[] { "application.updated" }, _log.Events.ToArray());
    }

    [Fact]
    public async Task Put_Returns404_WhenApplicationDoesNotExist()
    {
        _applications.UpdateResult = ServiceResult<ApplicationDto>.NotFound("nope");

        var response = await _client.PutAsJsonAsync($"/api/applications/{Guid.NewGuid()}", new { name = "x" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- POST /api/applications/{id}/secret ----------

    [Fact]
    public async Task PostSecret_ReturnsNewSecret_WithNoStore()
    {
        var id = Guid.NewGuid();

        var response = await _client.PostAsync($"/api/applications/{id}/secret", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var body = await response.Content.ReadFromJsonAsync<ApplicationCredentialsDto>();
        Assert.Equal("s3cr3t-shown-once", body!.ClientSecret);
        Assert.Equal(id, _applications.LastId);
        Assert.Equal(new[] { "application.secret_regenerated" }, _log.Events.ToArray());
    }

    [Fact]
    public async Task PostSecret_Returns409_ForPublicClient()
    {
        _applications.RegenerateResult = ServiceResult<ApplicationCredentialsDto>.Conflict("public client");

        var response = await _client.PostAsync($"/api/applications/{Guid.NewGuid()}/secret", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- DELETE /api/applications/{id} ----------

    [Fact]
    public async Task Delete_Returns204()
    {
        var id = Guid.NewGuid();

        var response = await _client.DeleteAsync($"/api/applications/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(id, _applications.LastId);
        Assert.Equal(new[] { "application.deleted" }, _log.Events.ToArray());
    }

    [Fact]
    public async Task Delete_Returns404_WhenApplicationDoesNotExist()
    {
        _applications.DeleteResult = ServiceResult.NotFound("nope");

        var response = await _client.DeleteAsync($"/api/applications/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
