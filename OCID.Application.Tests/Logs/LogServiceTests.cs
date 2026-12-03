using OCID.Application.Common;
using OCID.Application.Services;
using OCID.Application.Tests.Fakes;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;

namespace OCID.Application.Tests.Logs;

public sealed class LogServiceTests
{
    private readonly FakeLogRepository _repository = new();
    private readonly LogService _service;

    public LogServiceTests() => _service = new LogService(_repository);

    [Fact]
    public async Task Query_TrimsSearchAndReturnsPagedLogDtos()
    {
        var matching = AddLog("user.created", DateTimeOffset.Parse("2026-01-02T00:00:00Z"));
        AddLog("role.updated", DateTimeOffset.Parse("2026-01-03T00:00:00Z"));
        AddLog("user.deleted", DateTimeOffset.Parse("2026-01-01T00:00:00Z"));

        var result = await _service.QueryAsync(new PageQuery(q: " user ", skip: 0, take: 1));

        Assert.Equal("user", _repository.LastSearch);
        Assert.Equal(0, _repository.LastSkip);
        Assert.Equal(1, _repository.LastTake);
        Assert.Equal(2, result.Total);
        Assert.Equal(matching.Id, Assert.Single(result.Items).Id);
        Assert.Equal(0, result.Skip);
        Assert.Equal(1, result.Take);
    }

    [Fact]
    public async Task Get_ReturnsLog_WhenItExists()
    {
        var userId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();
        var log = AddLog("client.authenticated", DateTimeOffset.UtcNow, userId, applicationId, "127.0.0.1");

        var result = await _service.GetAsync(log.Id);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal(new LogDto(log.Id, log.Event, log.Timestamp, userId, applicationId, "127.0.0.1"), result.Value);
    }

    [Fact]
    public async Task Get_ReturnsNotFound_WhenLogDoesNotExist()
    {
        var result = await _service.GetAsync(Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Null(result.Value);
    }

    private LogEntry AddLog(
        string eventName,
        DateTimeOffset timestamp,
        Guid? userId = null,
        Guid? applicationId = null,
        string? ipAddress = null)
    {
        var log = new LogEntry
        {
            Id = Guid.NewGuid(),
            Event = eventName,
            Timestamp = timestamp,
            UserId = userId,
            ApplicationId = applicationId,
            IpAddress = ipAddress
        };
        _repository.Logs.Add(log);
        return log;
    }
}