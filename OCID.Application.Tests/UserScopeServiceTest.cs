
using Bogus;
using OCID.Application.Services;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Tests.FakeRepository;

namespace OCID.Application.Tests;

public class UserScopeServiceTests
{
    private readonly FakeUserScopeRepository _repository;
    private readonly UserScopeService _service;
    private readonly Faker<UserScope> _faker;

    public UserScopeServiceTests()
    {
        _repository = new FakeUserScopeRepository();
        _service = new UserScopeService(_repository);

        _faker = new Faker<UserScope>()
            .RuleFor(x => x.UserId, f => f.Random.Guid())
            .RuleFor(x => x.ScopeId, f => f.Random.Guid())
            .RuleFor(x => x.GrantedById, f => f.Random.Guid())
            .RuleFor(x => x.GrantedAt, f => f.Date
                .RecentOffset()
                .ToUniversalTime())
            .RuleFor(x => x.DeactivatedAt, _ => null);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPagedUserScopes()
    {
        // Arrange
        var scopes = _faker.Generate(5);

        foreach (var scope in scopes)
            await _repository.AddAsync(scope);

        var query = new PageQuery(skip: 0, take: 10);

        // Act
        var result = await _service.GetAllAsync(query);

        // Assert
        Assert.Equal(5, result.Total);
        Assert.Equal(5, result.Items.Count);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnMatchingUserScopes()
    {
        // Arrange
        var userId = Guid.NewGuid();

        var scopes = _faker.Generate(3);

        foreach (var scope in scopes)
        {
            scope.UserId = userId;
            await _repository.AddAsync(scope);
        }

        await _repository.AddAsync(_faker.Generate());

        var query = new PageQuery(skip: 0, take: 10);

        // Act
        var result = await _service.GetByUserIdAsync(userId, query);

        // Assert
        Assert.Equal(3, result.Total);
        Assert.All(result.Items, x => Assert.Equal(userId, x.UserId));
    }

    [Fact]
    public async Task GetByScopeIdAsync_ShouldReturnMatchingUserScopes()
    {
        // Arrange
        var scopeId = Guid.NewGuid();

        var scopes = _faker.Generate(3);

        foreach (var scope in scopes)
        {
            scope.ScopeId = scopeId;
            await _repository.AddAsync(scope);
        }

        await _repository.AddAsync(_faker.Generate());

        var query = new PageQuery(skip: 0, take: 10);

        // Act
        var result = await _service.GetByScopeIdAsync(scopeId, query);

        // Assert
        Assert.Equal(3, result.Total);
        Assert.All(result.Items, x => Assert.Equal(scopeId, x.ScopeId));
    }

    [Fact]
    public async Task CreateAsync_ShouldAddUserScopeAndReturnScopeId()
    {
        // Arrange
        var scope = _faker.Generate();

        // Act
        var result = await _service.CreateAsync(scope);

        // Assert
        Assert.Equal(scope.ScopeId, result);
        Assert.Contains(
            _repository.UserScopes,
            x => x.UserId == scope.UserId &&
                 x.ScopeId == scope.ScopeId);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateUserScopeAndReturnScopeId()
    {
        // Arrange
        var scope = _faker.Generate();
        await _repository.AddAsync(scope);

        scope.DeactivatedAt = DateTimeOffset.UtcNow;

        // Act
        var result = await _service.UpdateAsync(scope);

        // Assert
        Assert.Equal(scope.ScopeId, result);

        Assert.Contains(
            _repository.UserScopes,
            x => x.UserId == scope.UserId &&
                 x.ScopeId == scope.ScopeId &&
                 x.DeactivatedAt == scope.DeactivatedAt);
    }

    [Fact]
    public async Task RemoveAsync_ShouldRemoveUserScope()
    {
        // Arrange
        var scope = _faker.Generate();
        await _repository.AddAsync(scope);

        // Act
        await _service.RemoveAsync(scope);

        // Assert
        Assert.DoesNotContain(
            _repository.UserScopes,
            x => x.UserId == scope.UserId &&
                 x.ScopeId == scope.ScopeId);
    }
}
