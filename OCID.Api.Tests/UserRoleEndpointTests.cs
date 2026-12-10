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
using OCID.Domain.Dto.User;

namespace OCID.Api.Tests;

public sealed class UserRoleEndpointTests : IAsyncLifetime
{
    private static readonly HttpMethod Query = new("QUERY");

    private readonly FakeUserRoleService _userRoles = new();
    private readonly SpyLogService _log = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddControllers().AddApplicationPart(typeof(UserRoleController).Assembly);
        builder.Services.AddSingleton<IUserRoleService>(_userRoles);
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

    [Fact]
    public async Task Query_ReturnsPagedAssignedUsers_AndPassesRoleAndCriteria()
    {
        var roleId = Guid.NewGuid();
        var user = new UserDto(Guid.NewGuid(), "user@ocid.test", false, DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow, []);
        _userRoles.QueryResult = ServiceResult<Paged<UserDto>>.Ok(new Paged<UserDto>([user], 11, 10, 5));
        var request = new HttpRequestMessage(Query, $"/api/user-roles/{roleId}")
        {
            Content = JsonContent.Create(new { q = "user", skip = 10, take = 5 }),
        };

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<Paged<UserDto>>();
        Assert.Equal(11, page!.Total);
        Assert.Equal(user.Id, Assert.Single(page.Items).Id);
        Assert.Equal(roleId, _userRoles.LastRoleId);
        Assert.Equal("user", _userRoles.LastQuery!.Q);
        Assert.Equal(10, _userRoles.LastQuery.Skip);
        Assert.Equal(5, _userRoles.LastQuery.Take);
    }

    [Fact]
    public async Task Query_Returns404_WhenRoleDoesNotExist()
    {
        _userRoles.QueryResult = ServiceResult<Paged<UserDto>>.NotFound("Role not found.");

        var response = await _client.SendAsync(new HttpRequestMessage(Query, $"/api/user-roles/{Guid.NewGuid()}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}