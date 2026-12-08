using Bogus;
using Microsoft.AspNetCore.Mvc;
using OCID.Api.Controllers;
using OCID.Application.Tests.FakeService;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace OCID.Api.Tests
{
    public sealed class UserScopeControllerTests
    {
        private readonly FakeUserScopeService _userScopeService = new();
        private readonly FakeLogService _logService = new();

        private readonly Faker<UserScope> _userScopeFaker;

        private readonly UserScopeController _controller;

        public UserScopeControllerTests()
        {
            _userScopeFaker = new Faker<UserScope>()
                .RuleFor(x => x.UserId, f => f.Random.Guid())
                .RuleFor(x => x.ScopeId, f => f.Random.Guid())
                .RuleFor(x => x.GrantedById, f => f.Random.Guid())
                .RuleFor(x => x.GrantedAt, f => f.Date.RecentOffset().ToUniversalTime())
                .RuleFor(x => x.DeactivatedAt, _ => null);

            _controller = new UserScopeController(_userScopeService, _logService);
            ConfigureControllerContext();
        }
        private void ConfigureControllerContext()
        {
            var services = new ServiceCollection();

            services.AddLogging();

            var serviceProvider = services.BuildServiceProvider();

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    RequestServices = serviceProvider
                }
            };
        }

        [Fact]
        public async Task GetAllAsync_ReturnsOk()
        {
            await _userScopeService.CreateAsync(_userScopeFaker.Generate());

            var result = await _controller.GetAllAsync(new PageQuery());

            Assert.IsType<OkObjectResult>(result.Result);
        }

        [Fact]
        public async Task GetByUserIdAsync_ReturnsOk()
        {
            var userScope = _userScopeFaker.Generate();
            await _userScopeService.CreateAsync(userScope);

            var result = await _controller.GetByUserIdAsync(
                userScope.UserId,
                new PageQuery());

            Assert.IsType<OkObjectResult>(result.Result);
        }

        [Fact]
        public async Task GetByScopeIdAsync_ReturnsOk()
        {
            var userScope = _userScopeFaker.Generate();
            await _userScopeService.CreateAsync(userScope);

            var result = await _controller.GetByScopeIdAsync(
                userScope.ScopeId,
                new PageQuery());

            Assert.IsType<OkObjectResult>(result.Result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsCreated()
        {
            var userScope = _userScopeFaker.Generate();

            var request = new CreateUserScopeRequest(
                UserId: userScope.UserId,
                ScopeId:  userScope.ScopeId,
                GrantedById: userScope.GrantedById
            );

            var result = await _controller.CreateAsync(request);

            Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Contains("UserScope.Created", _logService.Events);
        }

        [Fact]
        public async Task CreateAsync_WhenUserScopeAlreadyExists_ReturnsConflict()
        {
            // Arrange
            var userScope = _userScopeFaker.Generate();

            await _userScopeService.CreateAsync(userScope);

            var request = new CreateUserScopeRequest
            (
                UserId: userScope.UserId,
                ScopeId: userScope.ScopeId,
                GrantedById: Guid.NewGuid()
            );

            // Act
            var result = await _controller.CreateAsync(
                request,
                CancellationToken.None);

            // Assert
            var conflictResult = Assert.IsType<ConflictObjectResult>(result.Result);

            Assert.Equal(
                "This user scope already exists.",
                conflictResult.Value);

            Assert.DoesNotContain("UserScope.Created", _logService.Events);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserScopeExists_ReturnsOk()
        {
            var userScope = _userScopeFaker.Generate();
            await _userScopeService.CreateAsync(userScope);

            var request = new UpdateUserScopeRequest(
                GrantedById: Guid.NewGuid(),
                DeactivatedAt: DateTimeOffset.UtcNow
            );

            var result = await _controller.UpdateAsync(
                userScope.UserId,
                userScope.ScopeId,
                request);

            Assert.IsType<OkObjectResult>(result.Result);
            Assert.Contains("UserScope.Updated", _logService.Events);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserScopeDoesNotExist_ReturnsNotFound()
        {
            var request = new UpdateUserScopeRequest(
                GrantedById: Guid.NewGuid(),
                DeactivatedAt: DateTimeOffset.Now
            );

            var result = await _controller.UpdateAsync(
                Guid.NewGuid(),
                Guid.NewGuid(),
                request);

            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task DeleteAsync_WhenUserScopeExists_ReturnsNoContent()
        {
            var userScope = _userScopeFaker.Generate();
            await _userScopeService.CreateAsync(userScope);

            var result = await _controller.RemoveAsync(
                userScope.UserId,
                userScope.ScopeId);

            Assert.IsType<NoContentResult>(result);
            Assert.Contains("UserScope.Deleted", _logService.Events);
        }

        [Fact]
        public async Task DeleteAsync_WhenUserScopeDoesNotExist_ReturnsNotFound()
        {
            var result = await _controller.RemoveAsync(
                Guid.NewGuid(),
                Guid.NewGuid());

            Assert.IsType<NotFoundResult>(result);
        }
    }
}
