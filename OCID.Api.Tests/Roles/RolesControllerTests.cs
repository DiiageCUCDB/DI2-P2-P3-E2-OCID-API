using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using OCID.Api.Controllers;
using OCID.Api.Tests.Fakes;
using OCID.Application.Common;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Role;

namespace OCID.Api.Tests.Roles;

public class RolesControllerTests
{
    private readonly FakeRoleService _roles = new();
    private readonly SpyLogService _log = new();
    private readonly RolesController _controller;

    public RolesControllerTests()
    {
        _controller = new RolesController(_roles, _log)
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

    // ---------- Structure ----------

    [Fact]
    public void Controller_InheritsFromBaseController()
        => Assert.True(typeof(BaseController).IsAssignableFrom(typeof(RolesController)));

    [Fact]
    public void Filter_IsExposedWithTheQueryVerb_AndNotWithGet()
    {
        var action = typeof(RolesController).GetMethod(nameof(RolesController.Query))!;

        var verbs = action.GetCustomAttributes<Attribute>()
            .OfType<IActionHttpMethodProvider>()
            .SelectMany(p => p.HttpMethods ?? [])
            .ToArray();

        Assert.Equal(new[] { "QUERY" }, verbs);
    }

    [Fact]
    public void OnlyGetById_IsExposedWithGet()
    {
        var getActions = typeof(RolesController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<HttpGetAttribute>() is not null)
            .Select(m => m.Name)
            .ToArray();

        Assert.Equal(new[] { nameof(RolesController.GetById) }, getActions);
    }

    // ---------- Query ----------

    [Fact]
    public async Task Query_PassesTheBodyToTheService_AndReturnsOk()
    {
        var query = new PageQuery(q: "adm", skip: 5, take: 10);

        var result = await _controller.Query(query, default);

        Assert.Same(query, _roles.LastQuery);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(_roles.QueryResult, ok.Value);
    }

    [Fact]
    public async Task Query_UsesDefaultPaging_WhenBodyIsMissing()
    {
        await _controller.Query(null, default);

        Assert.NotNull(_roles.LastQuery);
        Assert.Null(_roles.LastQuery!.Q);
        Assert.Equal(0, _roles.LastQuery.Skip);
        Assert.Equal(PageQuery.DefaultTake, _roles.LastQuery.Take);
    }

    [Fact]
    public async Task Query_DoesNotWriteAnAuditLog()
    {
        await _controller.Query(new PageQuery(), default);

        Assert.Empty(_log.Events);
    }

    // ---------- GetById ----------

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var result = await _controller.GetById(FakeRoleService.Sample.Id, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(FakeRoleService.Sample, ok.Value);
        Assert.Equal(FakeRoleService.Sample.Id, _roles.LastId);
    }

    [Fact]
    public async Task GetById_Returns404ProblemDetails_WhenNotFound()
    {
        _roles.GetResult = ServiceResult<RoleDto>.NotFound("Role not found.");

        var result = await _controller.GetById(Guid.NewGuid(), default);

        AssertProblem(result.Result, StatusCodes.Status404NotFound, "Role not found.");
    }

    // ---------- Create ----------

    [Fact]
    public async Task Create_Returns201WithLocation_AndWritesAuditLog()
    {
        var request = new SaveRoleRequest { Name = "admin" };

        var result = await _controller.Create(request, default);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(RolesController.GetById), created.ActionName);
        Assert.Equal(FakeRoleService.Sample.Id, created.RouteValues!["id"]);
        Assert.Same(FakeRoleService.Sample, created.Value);
        Assert.Same(request, _roles.LastRequest);
        Assert.Equal(new[] { "role.created" }, _log.Events.ToArray());
    }

    [Theory]
    [InlineData(ResultStatus.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ResultStatus.Invalid, StatusCodes.Status400BadRequest)]
    public async Task Create_MapsFailuresToProblemDetails_WithoutAuditLog(ResultStatus status, int expectedCode)
    {
        _roles.CreateResult = status == ResultStatus.Conflict
            ? ServiceResult<RoleDto>.Conflict("boom")
            : ServiceResult<RoleDto>.Invalid("boom");

        var result = await _controller.Create(new SaveRoleRequest { Name = "x" }, default);

        AssertProblem(result.Result, expectedCode, "boom");
        Assert.Empty(_log.Events);
    }

    [Fact]
    public async Task Create_StillReturns201_WhenAuditLogFails()
    {
        _log.ThrowOnCreate = true;

        var result = await _controller.Create(new SaveRoleRequest { Name = "admin" }, default);

        Assert.IsType<CreatedAtActionResult>(result.Result);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_ReturnsOk_AndWritesAuditLog()
    {
        var id = Guid.NewGuid();
        var request = new SaveRoleRequest { Name = "admin" };

        var result = await _controller.Update(id, request, default);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(id, _roles.LastId);
        Assert.Same(request, _roles.LastRequest);
        Assert.Equal(new[] { "role.updated" }, _log.Events.ToArray());
    }

    [Theory]
    [InlineData(ResultStatus.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ResultStatus.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ResultStatus.Invalid, StatusCodes.Status400BadRequest)]
    public async Task Update_MapsFailuresToProblemDetails_WithoutAuditLog(ResultStatus status, int expectedCode)
    {
        _roles.UpdateResult = status switch
        {
            ResultStatus.NotFound => ServiceResult<RoleDto>.NotFound("boom"),
            ResultStatus.Conflict => ServiceResult<RoleDto>.Conflict("boom"),
            _ => ServiceResult<RoleDto>.Invalid("boom"),
        };

        var result = await _controller.Update(Guid.NewGuid(), new SaveRoleRequest { Name = "x" }, default);

        AssertProblem(result.Result, expectedCode, "boom");
        Assert.Empty(_log.Events);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_Returns204_AndWritesAuditLog()
    {
        var id = Guid.NewGuid();

        var result = await _controller.Delete(id, default);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(id, _roles.LastId);
        Assert.Equal(new[] { "role.deleted" }, _log.Events.ToArray());
    }

    [Theory]
    [InlineData(ResultStatus.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ResultStatus.Conflict, StatusCodes.Status409Conflict)]
    public async Task Delete_MapsFailuresToProblemDetails_WithoutAuditLog(ResultStatus status, int expectedCode)
    {
        _roles.DeleteResult = status == ResultStatus.NotFound
            ? ServiceResult.NotFound("boom")
            : ServiceResult.Conflict("boom");

        var result = await _controller.Delete(Guid.NewGuid(), default);

        AssertProblem(result, expectedCode, "boom");
        Assert.Empty(_log.Events);
    }

    // ---------- helpers ----------

    private static void AssertProblem(IActionResult? result, int expectedStatus, string expectedDetail)
    {
        var objectResult = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(expectedStatus, objectResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    /// <summary>Fabrique minimale : évite d'enregistrer toute la pile MVC pour tester un contrôleur isolé.</summary>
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