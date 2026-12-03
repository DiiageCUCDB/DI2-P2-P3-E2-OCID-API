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
using OCID.Domain.Dto.Role;

namespace OCID.Api.Tests.Roles;

/// <summary>
/// Teste le routage réel (verbe <c>QUERY</c>, binding du corps, validation automatique) en démarrant Kestrel sur un
/// port local libre, avec des services factices : aucune base de données ni application complète n'est nécessaire.
/// </summary>
public sealed class RolesEndpointTests : IAsyncLifetime
{
    private static readonly HttpMethod Query = new("QUERY");

    private readonly FakeRoleService _roles = new();
    private readonly SpyLogService _log = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        builder.Services.AddControllers().AddApplicationPart(typeof(RolesController).Assembly);
        builder.Services.AddSingleton<IRoleService>(_roles);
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

    // ---------- QUERY /api/roles ----------

    [Fact]
    public async Task Query_WithBody_ReturnsPagedResult_AndPassesFilterToService()
    {
        var request = new HttpRequestMessage(Query, "/api/roles")
        {
            Content = JsonContent.Create(new { q = "adm", skip = 5, take = 10 }),
        };

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<Paged<RoleDto>>();
        Assert.Equal(1, page!.Total);
        Assert.Equal("admin", page.Items[0].Name);
        Assert.Equal("adm", _roles.LastQuery!.Q);
        Assert.Equal(5, _roles.LastQuery.Skip);
        Assert.Equal(10, _roles.LastQuery.Take);
    }

    [Fact]
    public async Task Query_ClampsPaging_ThroughPageQueryConstructor()
    {
        var request = new HttpRequestMessage(Query, "/api/roles")
        {
            Content = JsonContent.Create(new { skip = -5, take = 1000 }),
        };

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, _roles.LastQuery!.Skip);
        Assert.Equal(PageQuery.MaxTake, _roles.LastQuery.Take);
    }

    [Fact]
    public async Task Query_WithoutBody_UsesDefaults()
    {
        var response = await _client.SendAsync(new HttpRequestMessage(Query, "/api/roles"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(_roles.LastQuery!.Q);
        Assert.Equal(0, _roles.LastQuery.Skip);
        Assert.Equal(PageQuery.DefaultTake, _roles.LastQuery.Take);
    }

    [Fact]
    public async Task Get_OnTheCollection_IsNotAllowed_BecauseFilteringUsesQuery()
    {
        var response = await _client.GetAsync("/api/roles");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Null(_roles.LastQuery);
    }

    // ---------- GET /api/roles/{id} ----------

    [Fact]
    public async Task GetById_ReturnsRole()
    {
        var response = await _client.GetAsync($"/api/roles/{FakeRoleService.Sample.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await response.Content.ReadFromJsonAsync<RoleDto>();
        Assert.Equal(FakeRoleService.Sample.Id, role!.Id);
    }

    [Fact]
    public async Task GetById_Returns404_WhenServiceReportsNotFound()
    {
        _roles.GetResult = ServiceResult<RoleDto>.NotFound("nope");

        var response = await _client.GetAsync($"/api/roles/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_Returns404_WhenIdIsNotAGuid()
    {
        var response = await _client.GetAsync("/api/roles/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(_roles.LastId);
    }

    // ---------- POST /api/roles ----------

    [Fact]
    public async Task Post_CreatesRole_Returns201WithLocationHeader()
    {
        var response = await _client.PostAsJsonAsync("/api/roles", new
        {
            name = "editor",
            description = "Can edit",
            scopes = new[] { "openid" },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith($"/api/roles/{FakeRoleService.Sample.Id}", response.Headers.Location!.ToString());
        Assert.Equal("editor", _roles.LastRequest!.Name);
        Assert.Equal(new[] { "openid" }, _roles.LastRequest.Scopes!.ToArray());
        Assert.Equal(new[] { "role.created" }, _log.Events.ToArray());
    }

    [Fact]
    public async Task Post_WithMissingName_Returns400_WithoutCallingTheService()
    {
        var response = await _client.PostAsJsonAsync("/api/roles", new { description = "no name" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(_roles.LastRequest);
    }

    [Fact]
    public async Task Post_WithTooLongName_Returns400_WithoutCallingTheService()
    {
        var response = await _client.PostAsJsonAsync("/api/roles", new { name = new string('n', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(_roles.LastRequest);
    }

    [Fact]
    public async Task Post_Returns409_WhenNameAlreadyExists()
    {
        _roles.CreateResult = ServiceResult<RoleDto>.Conflict("exists");

        var response = await _client.PostAsJsonAsync("/api/roles", new { name = "admin" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- PUT /api/roles/{id} ----------

    [Fact]
    public async Task Put_ReplacesRole()
    {
        var id = Guid.NewGuid();

        var response = await _client.PutAsJsonAsync($"/api/roles/{id}", new { name = "renamed" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, _roles.LastId);
        Assert.Equal("renamed", _roles.LastRequest!.Name);
    }

    [Fact]
    public async Task Put_Returns404_WhenRoleDoesNotExist()
    {
        _roles.UpdateResult = ServiceResult<RoleDto>.NotFound("nope");

        var response = await _client.PutAsJsonAsync($"/api/roles/{Guid.NewGuid()}", new { name = "x" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- DELETE /api/roles/{id} ----------

    [Fact]
    public async Task Delete_Returns204()
    {
        var id = Guid.NewGuid();

        var response = await _client.DeleteAsync($"/api/roles/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(id, _roles.LastId);
    }

    [Fact]
    public async Task Delete_Returns409_WhenRoleIsStillAssigned()
    {
        _roles.DeleteResult = ServiceResult.Conflict("assigned");

        var response = await _client.DeleteAsync($"/api/roles/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}