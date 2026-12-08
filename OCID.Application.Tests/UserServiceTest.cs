using Bogus;
using OCID.Application.Services;
using OCID.Domain.Dto;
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
            .RuleFor(x => x.IsOverlord, f => f.Random.Bool());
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
    public async Task CreateAsync_ShouldAddUserAndReturnId()
    {
        // Arrange
        var user = _userFaker.Generate();

        // Act
        var result = await _userService.CreateAsync(user, "test");

        // Assert
        Assert.Equal(user.Id, result);
        Assert.Contains(_userRepository.Users, x => x.Id == user.Id);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateUserAndReturnId()
    {
        // Arrange
        var user = _userFaker.Generate();
        await _userRepository.AddAsync(user);

        var updatedEmail = "updated@example.com";
        user.Email = updatedEmail;

        // Act
        var result = await _userService.UpdateAsync(user);

        // Assert
        Assert.Equal(user.Id, result);
        Assert.Contains(
            _userRepository.Users,
            x => x.Email == updatedEmail);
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
