using OCID.Application.Common;
using OCID.Application.Services;
using OCID.Application.Tests.Fakes;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;

namespace OCID.Application.Tests;

public sealed class UserRoleServiceTests
{
    private readonly FakeUserRoleRepository _repository = new();
    private readonly UserRoleService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _roleId = Guid.NewGuid();

    public UserRoleServiceTests()
    {
        _service = new UserRoleService(_repository);
        _repository.Users.Add(_userId);
        _repository.Roles.Add(_roleId);
    }

    [Fact]
    public async Task QueryUsers_ReturnsPagedAssignedUsers()
    {
        var user = new UserDto(_userId, "user@ocid.test", false, DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow, []);
        _repository.QueryUsersResult.Add(user);

        var result = await _service.QueryUsersAsync(_roleId, new PageQuery(q: "user", take: 5));

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Same(user, Assert.Single(result.Value!.Items));
        Assert.Equal(1, result.Value.Total);
        Assert.Equal(5, result.Value.Take);
    }

    [Fact]
    public async Task QueryUsers_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        var result = await _service.QueryUsersAsync(Guid.NewGuid(), new PageQuery());

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Assign_AddsRoleForUser_AndIsIdempotent()
    {
        var first = await _service.AssignAsync(_userId, _roleId);
        var second = await _service.AssignAsync(_userId, _roleId);

        Assert.Equal(ResultStatus.Ok, first.Status);
        Assert.Equal(ResultStatus.Ok, second.Status);
        Assert.Contains((_userId, _roleId), _repository.Assignments);
        Assert.Single(_repository.Assignments);
    }

    [Fact]
    public async Task Assign_ReturnsNotFound_WhenUserDoesNotExist()
    {
        var result = await _service.AssignAsync(Guid.NewGuid(), _roleId);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Empty(_repository.Assignments);
    }

    [Fact]
    public async Task Assign_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        var result = await _service.AssignAsync(_userId, Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Empty(_repository.Assignments);
    }

    [Fact]
    public async Task Remove_DeletesAssignment_AndIsIdempotent()
    {
        _repository.Assignments.Add((_userId, _roleId));

        var first = await _service.RemoveAsync(_userId, _roleId);
        var second = await _service.RemoveAsync(_userId, _roleId);

        Assert.Equal(ResultStatus.Ok, first.Status);
        Assert.Equal(ResultStatus.Ok, second.Status);
        Assert.Empty(_repository.Assignments);
    }

    [Fact]
    public async Task Remove_ReturnsNotFound_WhenUserDoesNotExist()
    {
        var result = await _service.RemoveAsync(Guid.NewGuid(), _roleId);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Remove_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        var result = await _service.RemoveAsync(_userId, Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }
}