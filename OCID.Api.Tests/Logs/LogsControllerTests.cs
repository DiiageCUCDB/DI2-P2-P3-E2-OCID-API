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

namespace OCID.Api.Tests.Logs;

public sealed class LogsControllerTests
{
    private readonly SpyLogService _logs = new();
    private readonly LogsController _controller;

    public LogsControllerTests()
    {
        _controller = new LogsController(_logs)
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
    public void Query_UsesQueryVerb()
    {
        var action = typeof(LogsController).GetMethod(nameof(LogsController.Query))!;
        var verbs = action.GetCustomAttributes<Attribute>()
            .OfType<IActionHttpMethodProvider>()
            .SelectMany(provider => provider.HttpMethods ?? [])
            .ToArray();

        Assert.Equal(new[] { "QUERY" }, verbs);
    }

    [Fact]
    public void GetById_IsExposedWithGet()
    {
        var action = typeof(LogsController).GetMethod(nameof(LogsController.GetById))!;

        Assert.Equal("{id:guid}", action.GetCustomAttribute<HttpGetAttribute>()!.Template);
    }

    [Fact]
    public async Task Query_PassesBodyToService_AndReturnsPagedResult()
    {
        var query = new PageQuery(q: "user", skip: 5, take: 10);

        var result = await _controller.Query(query, default);

        Assert.Same(query, _logs.LastQuery);
        Assert.Same(_logs.QueryResult, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Query_UsesDefaultPaging_WhenBodyIsMissing()
    {
        await _controller.Query(null, default);

        Assert.NotNull(_logs.LastQuery);
        Assert.Null(_logs.LastQuery!.Q);
        Assert.Equal(0, _logs.LastQuery.Skip);
        Assert.Equal(PageQuery.DefaultTake, _logs.LastQuery.Take);
    }

    [Fact]
    public async Task GetById_ReturnsLog_WhenFound()
    {
        var result = await _controller.GetById(SpyLogService.Sample.Id, default);

        Assert.Same(SpyLogService.Sample, Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(SpyLogService.Sample.Id, _logs.LastId);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _logs.GetResult = ServiceResult<LogDto>.NotFound("Log not found.");

        var result = await _controller.GetById(Guid.NewGuid(), default);

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result.Result).Value);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
        Assert.Equal("Log not found.", problem.Detail);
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