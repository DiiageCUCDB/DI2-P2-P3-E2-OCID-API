using Bogus;
using Microsoft.AspNetCore.Mvc;
using OCID.Api.Controllers;
using OCID.Domain.Dto;
using OCID.Infrastructure.Entities;
using OCID.Application.Tests.FakeService;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
                .RuleFor(x => x.IsOverlord, f => f.Random.Bool());

            _controller = new UserController(_userService, _logService);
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
        public async Task GetByIdAsync_WhenUserDoesNotExist_ReturnsNotFound()
        {
            var result = await _controller.GetByIdAsync(Guid.NewGuid());

            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsCreated()
        {
            var user = _userFaker.Generate();

            var request = new CreateUserRequest(
                Email: user.Email,
                Password: user.PasswordHash,
                IsOverlord: user.IsOverlord
            );

            var result = await _controller.CreateAsync(request);

            Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Contains("User.Created", _logService.Events);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserExists_ReturnsOk()
        {
            var user = _userFaker.Generate();
            await _userService.CreateAsync(user, "test");

            var request = new UpdateUserRequest(
                Email: _userFaker.Generate().Email,
                IsOverlord: user.IsOverlord
            );

            var result = await _controller.UpdateAsync(user.Id, request);

            Assert.IsType<OkObjectResult>(result.Result);
            Assert.Contains("User.Updated", _logService.Events);
        }

        [Fact]
        public async Task UpdateAsync_WhenUserDoesNotExist_ReturnsNotFound()
        {
            var request = new UpdateUserRequest(
                Email: _userFaker.Generate().Email,
                IsOverlord: false
            );

            var result = await _controller.UpdateAsync(
                Guid.NewGuid(),
                request);

            Assert.IsType<NotFoundResult>(result.Result);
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
