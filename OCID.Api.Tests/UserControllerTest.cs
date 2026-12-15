using Bogus;
using Microsoft.AspNetCore.Mvc;
using OCID.Api.Controllers;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Application.Tests.FakeService;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OCID.Domain.Dto.User;

namespace OCID.Api.Tests
{
    public sealed class UserControllerTests
    {
        private readonly FakeUserService _userService = new();
        private readonly FakeLogService _logService = new();
        private readonly Faker<User> _userFaker;

        private readonly UserController _controller;

        public UserControllerTests()
        {
            _userFaker = new Faker<User>()
                .RuleFor(x => x.Email, f => f.Internet.Email())
                .RuleFor(x => x.PasswordHash, f => f.Random.AlphaNumeric(64))
                .RuleFor(x => x.IsDisabled, f => f.Random.Bool());

            _controller = new UserController(_userService, _logService);
            ConfigureControllerContext();
        }
        private void ConfigureControllerContext()
        {
            var services = new ServiceCollection();

            services.AddLogging();
            services.AddControllers();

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
            await _userService.CreateAsync(_userFaker.Generate(), "test");

            var result = await _controller.GetAllAsync(new PageQuery());

            Assert.IsType<OkObjectResult>(result.Result);
        }

        [Fact]
        public async Task GetByIdAsync_WhenUserExists_ReturnsOk()
        {
            var user = _userFaker.Generate();
            await _userService.CreateAsync(user, "test");

            var result = await _controller.GetByIdAsync(user.Id);

            Assert.IsType<OkObjectResult>(result.Result);
        }

        [Fact]
        public async Task GetByIdAsync_IncludesAssignedScopeNames()
        {
            var user = _userFaker.Generate();
            var scope = new Scope { Name = "openid" };
            user.UserScopes = [new UserScope { UserId = user.Id, ScopeId = scope.Id, Scope = scope }];
            await _userService.CreateAsync(user, "test");

            var result = await _controller.GetByIdAsync(user.Id);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var response = Assert.IsType<UserDto>(ok.Value);
            Assert.Equal("openid", Assert.Single(response.Scopes));
        }

        [Fact]
        public async Task GetByIdAsync_WhenUserDoesNotExist_ReturnsNotFound()
        {
            var result = await _controller.GetByIdAsync(Guid.NewGuid());

            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserExists_ReturnsOk()
        {
            var user = _userFaker.Generate();
            await _userService.CreateAsync(user, "test");

            var request = new UpdateUserRequest(
                Email: _userFaker.Generate().Email,
                IsDisabled: !user.IsDisabled,
                Scopes: ["openid"]
            );

            var result = await _controller.UpdateAsync(user.Id, request);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var response = Assert.IsType<UserDto>(ok.Value);
            Assert.Equal(new[] { "openid" }, response.Scopes);
            Assert.Contains("User.Updated", _logService.Events);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserDoesNotExist_ReturnsNotFound()
        {
            var request = new UpdateUserRequest(
                Email: _userFaker.Generate().Email,
                IsDisabled: false
            );

            var result = await _controller.UpdateAsync(
                Guid.NewGuid(),
                request);

            var notFound = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_WhenUserExists_ReturnsNoContent()
        {
            var user = _userFaker.Generate();
            await _userService.CreateAsync(user, "test");

            var result = await _controller.RemoveAsync(user.Id);

            Assert.IsType<NoContentResult>(result);
            Assert.Contains("User.Deleted", _logService.Events);
        }

        [Fact]
        public async Task DeleteAsync_WhenUserDoesNotExist_ReturnsNotFound()
        {
            var result = await _controller.RemoveAsync(Guid.NewGuid());

            Assert.IsType<NotFoundResult>(result);
        }

    }
}
