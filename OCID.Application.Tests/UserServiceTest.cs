using Bogus;
using OCID.Application.Common;
using OCID.Application.Services;
using OCID.Domain.Dto;
using OCID.Domain.Dto.User;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Tests.FakeRepository;

namespace OCID.Application.Tests;

public class UserServiceTests
{
    private readonly FakeUserRepository _userRepository;
    private readonly UserService _userService;
    private readonly Faker<User> _userFaker;

    public UserServiceTests()
    {
        _userRepository = new FakeUserRepository();
        _userService = new UserService(_userRepository);

        _userFaker = new Faker<User>()
            .RuleFor(x => x.Email, f => f.Internet.Email())
            .RuleFor(x => x.PasswordHash, f => f.Random.Hash())
            .RuleFor(x => x.IsDisabled, f => f.Random.Bool());
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPagedUsers()
    {
        // Arrange
        var users = _userFaker.Generate(5);

        foreach (var user in users)
            await _userRepository.AddAsync(user);

        var query = new PageQuery(skip: 0, take: 10);

        // Act
        var result = await _userService.GetAllAsync(query);

        // Assert
        Assert.Equal(5, result.Total);
        Assert.Equal(5, result.Items.Count);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnUser_WhenUserExists()
    {
        // Arrange
        var user = _userFaker.Generate();
        await _userRepository.AddAsync(user);

        // Act
        var result = await _userService.GetByIdAsync(user.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.Email, result.Email);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var result = await _userService.GetByIdAsync(userId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReplaceUserDetailsAndScopes()
    {
        // Arrange
        var user = _userFaker.Generate();
        await _userRepository.AddAsync(user);
        var scope = new Scope { Name = "openid" };
        _userRepository.Scopes.Add(scope);
        var request = new UpdateUserRequest("updated@example.com", !user.IsDisabled, ["openid"]);

        // Act
        var result = await _userService.UpdateAsync(user.Id, request, Guid.NewGuid());

        // Assert
        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal(request.Email, result.Value!.Email);
        Assert.Equal(request.IsDisabled, result.Value.IsDisabled);
        Assert.Equal("openid", Assert.Single(result.Value.UserScopes).Scope.Name);
    }

    [Fact]
    public async Task UpdateAsync_WithUnknownScope_ShouldReturnInvalidWithoutChangingUser()
    {
        var user = _userFaker.Generate();
        await _userRepository.AddAsync(user);

        // Act
        var result = await _userService.UpdateAsync(
            user.Id,
            new UpdateUserRequest("updated@example.com", !user.IsDisabled, ["unknown"]),
            null);

        // Assert
        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(user.Email, _userRepository.Users.Single().Email);
        Assert.Empty(_userRepository.Users.Single().UserScopes);
    }

    [Fact]
    public async Task RemoveAsync_ShouldRemoveUser()
    {
        // Arrange
        var user = _userFaker.Generate();
        await _userRepository.AddAsync(user);

        // Act
        await _userService.RemoveAsync(user);

        // Assert
        Assert.DoesNotContain(
            _userRepository.Users,
            x => x.Id == user.Id);
    }
}
