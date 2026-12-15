using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using OCID.Api.Attributes;
using OCID.Api.Controllers;
using OCID.Api.Tests.Fakes;
using OCID.Application.Common;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Api.Tests;

public sealed class UserRoleControllerTests
{
    private readonly FakeUserRoleService _userRoles = new();
    private readonly SpyLogService _log = new();
    private readonly UserRoleController _controller;

    public UserRoleControllerTests()
    {
        _controller = new UserRoleController(_userRoles, _log)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
                },
            },
            ProblemDetailsFactory = new TestProblemDetailsFactory(),
        };
    }

    [Fact]
    public void Controller_ExposesQueryPutAndDeleteOnTheUserRoleResource()
    {
        Assert.Equal("api/user-roles", Assert.Single(typeof(UserRoleController)
            .GetCustomAttributes<RouteAttribute>()).Template);
        Assert.Equal("{roleId:guid}", typeof(UserRoleController)
            .GetMethod(nameof(UserRoleController.QueryUsers))!.GetCustomAttribute<HttpQueryAttribute>()!.Template);
        Assert.Equal("{userId:guid}/{roleId:guid}", typeof(UserRoleController)
            .GetMethod(nameof(UserRoleController.Assign))!.GetCustomAttribute<HttpPutAttribute>()!.Template);
        Assert.Equal("{userId:guid}/{roleId:guid}", typeof(UserRoleController)
            .GetMethod(nameof(UserRoleController.Remove))!.GetCustomAttribute<HttpDeleteAttribute>()!.Template);
    }

    [Fact]
    public async Task QueryUsers_ReturnsPagedUsersAndPassesQueryToService()
    {
        var roleId = Guid.NewGuid();
        var user = new UserDto(Guid.NewGuid(), "user@ocid.test", false, DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow, []);
        var query = new PageQuery(q: "user", skip: 10, take: 5);
        _userRoles.QueryResult = ServiceResult<Paged<UserDto>>.Ok(new Paged<UserDto>([user], 11, 10, 5));

        var result = await _controller.QueryUsers(roleId, query, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(_userRoles.QueryResult.Value, ok.Value);
        Assert.Equal(roleId, _userRoles.LastRoleId);
        Assert.Same(query, _userRoles.LastQuery);
        Assert.Empty(_log.Events);
    }

    [Fact]
    public async Task QueryUsers_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        _userRoles.QueryResult = ServiceResult<Paged<UserDto>>.NotFound("missing");

        var result = await _controller.QueryUsers(Guid.NewGuid(), new PageQuery(), default);

        AssertProblem(result.Result!, StatusCodes.Status404NotFound, "missing");
    }

    [Fact]
    public async Task Assign_ReturnsNoContent_AndWritesAuditLog()
    {
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var result = await _controller.Assign(userId, roleId, default);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(userId, _userRoles.LastUserId);
        Assert.Equal(roleId, _userRoles.LastRoleId);
        Assert.Equal(new[] { "user.role.assigned" }, _log.Events);
    }

    [Fact]
    public async Task Assign_ReturnsNotFound_WithoutAuditLog_WhenEntityIsMissing()
    {
        _userRoles.AssignResult = ServiceResult.NotFound("missing");

        var result = await _controller.Assign(Guid.NewGuid(), Guid.NewGuid(), default);

        AssertProblem(result, StatusCodes.Status404NotFound, "missing");
        Assert.Empty(_log.Events);
    }

    [Fact]
    public async Task Remove_ReturnsNoContent_AndWritesAuditLog()
    {
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var result = await _controller.Remove(userId, roleId, default);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(userId, _userRoles.LastUserId);
        Assert.Equal(roleId, _userRoles.LastRoleId);
        Assert.Equal(new[] { "user.role.removed" }, _log.Events);
    }

    [Fact]
    public async Task Remove_ReturnsNotFound_WithoutAuditLog_WhenEntityIsMissing()
    {
        _userRoles.RemoveResult = ServiceResult.NotFound("missing");

        var result = await _controller.Remove(Guid.NewGuid(), Guid.NewGuid(), default);

        AssertProblem(result, StatusCodes.Status404NotFound, "missing");
        Assert.Empty(_log.Events);
    }

    private static void AssertProblem(IActionResult result, int expectedStatus, string expectedDetail)
    {
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(expectedStatus, objectResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    private sealed class TestProblemDetailsFactory : ProblemDetailsFactory
    {
        public override ProblemDetails CreateProblemDetails(
            HttpContext httpContext, int? statusCode = null, string? title = null,
            string? type = null, string? detail = null, string? instance = null)
            => new() { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };

        public override ValidationProblemDetails CreateValidationProblemDetails(
            HttpContext httpContext, ModelStateDictionary modelStateDictionary,
            int? statusCode = null, string? title = null, string? type = null,
            string? detail = null, string? instance = null)
            => new(modelStateDictionary) { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };
    }
}