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
using OCID.Domain.Dto.Applications;

namespace OCID.Api.Tests.Applications;

public class ApplicationsControllerTests
{
    private readonly FakeApplicationService _applications = new();
    private readonly SpyLogService _log = new();
    private readonly ApplicationsController _controller;

    public ApplicationsControllerTests()
    {
        _controller = new ApplicationsController(_applications, _log)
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
        => Assert.True(typeof(BaseController).IsAssignableFrom(typeof(ApplicationsController)));

    [Fact]
    public void Filter_IsExposedWithTheQueryVerb()
    {
        var verbs = typeof(ApplicationsController).GetMethod(nameof(ApplicationsController.Query))!
            .GetCustomAttributes<Attribute>()
            .OfType<IActionHttpMethodProvider>()
            .SelectMany(p => p.HttpMethods ?? [])
            .ToArray();

        Assert.Equal(new[] { "QUERY" }, verbs);
    }

    [Fact]
    public void OnlyGetById_IsExposedWithGet()
    {
        var getActions = typeof(ApplicationsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<HttpGetAttribute>() is not null)
            .Select(m => m.Name)
            .ToArray();

        Assert.Equal(new[] { nameof(ApplicationsController.GetById) }, getActions);
    }

    // ---------- Query ----------

    [Fact]
    public async Task Query_PassesTheBodyToTheService_AndReturnsOk_WithoutAuditLog()
    {
        var query = new PageQuery(q: "crm", skip: 2, take: 5);

        var result = await _controller.Query(query, default);

        Assert.Same(query, _applications.LastQuery);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(_applications.QueryResult, ok.Value);
        Assert.Empty(_log.Events);
    }

    [Fact]
    public async Task Query_UsesDefaultPaging_WhenBodyIsMissing()
    {
        await _controller.Query(null, default);

        Assert.Null(_applications.LastQuery!.Q);
        Assert.Equal(0, _applications.LastQuery.Skip);
        Assert.Equal(PageQuery.DefaultTake, _applications.LastQuery.Take);
    }

    // ---------- GetById ----------

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var result = await _controller.GetById(FakeApplicationService.Sample.Id, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(FakeApplicationService.Sample, ok.Value);
    }

    [Fact]
    public async Task GetById_Returns404ProblemDetails_WhenNotFound()
    {
        _applications.GetResult = ServiceResult<ApplicationDto>.NotFound("Application not found.");

        var result = await _controller.GetById(Guid.NewGuid(), default);

        AssertProblem(result.Result, StatusCodes.Status404NotFound, "Application not found.");
    }

    // ---------- Create ----------

    [Fact]
    public async Task Create_Returns201WithLocationAndSecret_NoStore_AndWritesAuditLog()
    {
        var request = new CreateApplicationRequest { Name = "CRM", IsConfidential = true };

        var result = await _controller.Create(request, default);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(ApplicationsController.GetById), created.ActionName);
        Assert.Equal(FakeApplicationService.Sample.Id, created.RouteValues!["id"]);
        Assert.Same(FakeApplicationService.SampleCredentials, created.Value);
        Assert.Same(request, _applications.LastCreate);
        Assert.Equal("no-store", _controller.Response.Headers.CacheControl.ToString());
        Assert.Equal(new[] { "application.created" }, _log.Events.ToArray());
    }

    [Theory]
    [InlineData(ResultStatus.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ResultStatus.Invalid, StatusCodes.Status400BadRequest)]
    public async Task Create_MapsFailuresToProblemDetails_WithoutAuditLog(ResultStatus status, int expectedCode)
    {
        _applications.CreateResult = status == ResultStatus.Conflict
            ? ServiceResult<ApplicationCredentialsDto>.Conflict("boom")
            : ServiceResult<ApplicationCredentialsDto>.Invalid("boom");

        var result = await _controller.Create(new CreateApplicationRequest { Name = "x" }, default);

        AssertProblem(result.Result, expectedCode, "boom");
        Assert.Empty(_log.Events);
    }

    [Fact]
    public async Task Create_StillReturns201_WhenAuditLogFails()
    {
        _log.ThrowOnCreate = true;

        var result = await _controller.Create(new CreateApplicationRequest { Name = "x" }, default);

        Assert.IsType<CreatedAtActionResult>(result.Result);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_ReturnsOk_AndWritesAuditLog()
    {
        var id = Guid.NewGuid();
        var request = new UpdateApplicationRequest { Name = "CRM v2" };

        var result = await _controller.Update(id, request, default);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(id, _applications.LastId);
        Assert.Same(request, _applications.LastUpdate);
        Assert.Equal(new[] { "application.updated" }, _log.Events.ToArray());
    }

    [Theory]
    [InlineData(ResultStatus.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ResultStatus.Invalid, StatusCodes.Status400BadRequest)]
    public async Task Update_MapsFailuresToProblemDetails_WithoutAuditLog(ResultStatus status, int expectedCode)
    {
        _applications.UpdateResult = status == ResultStatus.NotFound
            ? ServiceResult<ApplicationDto>.NotFound("boom")
            : ServiceResult<ApplicationDto>.Invalid("boom");

        var result = await _controller.Update(Guid.NewGuid(), new UpdateApplicationRequest { Name = "x" }, default);

        AssertProblem(result.Result, expectedCode, "boom");
        Assert.Empty(_log.Events);
    }

    // ---------- RegenerateSecret ----------

    [Fact]
    public async Task RegenerateSecret_ReturnsOkWithSecret_NoStore_AndWritesAuditLog()
    {
        var id = Guid.NewGuid();

        var result = await _controller.RegenerateSecret(id, default);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(FakeApplicationService.SampleCredentials, ok.Value);
        Assert.Equal(id, _applications.LastId);
        Assert.Equal("no-store", _controller.Response.Headers.CacheControl.ToString());
        Assert.Equal(new[] { "application.secret_regenerated" }, _log.Events.ToArray());
    }

    [Theory]
    [InlineData(ResultStatus.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ResultStatus.Conflict, StatusCodes.Status409Conflict)]
    public async Task RegenerateSecret_MapsFailuresToProblemDetails_WithoutAuditLog(ResultStatus status, int expectedCode)
    {
        _applications.RegenerateResult = status == ResultStatus.NotFound
            ? ServiceResult<ApplicationCredentialsDto>.NotFound("boom")
            : ServiceResult<ApplicationCredentialsDto>.Conflict("boom");

        var result = await _controller.RegenerateSecret(Guid.NewGuid(), default);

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
        Assert.Equal(id, _applications.LastId);
        Assert.Equal(new[] { "application.deleted" }, _log.Events.ToArray());
    }

    [Fact]
    public async Task Delete_Returns404ProblemDetails_WithoutAuditLog_WhenMissing()
    {
        _applications.DeleteResult = ServiceResult.NotFound("boom");

        var result = await _controller.Delete(Guid.NewGuid(), default);

        AssertProblem(result, StatusCodes.Status404NotFound, "boom");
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
