using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OCID.Application.Services;
using OCID.Domain.Dto.ExternalIdentity;
using OCID.Infrastructure.Data;
using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Repositories;

namespace OCID.Api.Tests.Auth;

public sealed class ExternalIdentityServiceTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly ExternalIdentityService _service;

    public ExternalIdentityServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        var factory = new TestDbContextFactory(_connection);
        _service = new ExternalIdentityService(
            new ExternalIdentityRepository(factory, new EphemeralDataProtectionProvider()));
    }

    [Fact]
    public async Task SignInOrCreate_CreatesIdentityAndProtectsProviderTokens()
    {
        var profile = Profile("alice@example.com");

        var result = await _service.SignInOrCreateExternalAsync(profile);

        Assert.Equal(ExternalAuthOutcome.Succeeded, result.Outcome);
        Assert.NotNull(result.UserId);
        var identity = await _db.ExternalIdentities.SingleAsync();
        Assert.NotEqual(profile.AccessToken, identity.ProtectedAccessToken);
        Assert.Equal(profile.AccessToken, await _service.GetExternalAccessTokenAsync(result.UserId!.Value, "github"));
        Assert.Equal("alice@example.com", result.Email);
    }

    [Fact]
    public async Task SignInOrCreate_DoesNotAutomaticallyLinkAnExistingEmail()
    {
        _db.Users.Add(new User { Email = "ALICE@example.com", PasswordHash = "local-password" });
        await _db.SaveChangesAsync();

        var result = await _service.SignInOrCreateExternalAsync(Profile("alice@example.com"));

        Assert.Equal(ExternalAuthOutcome.ExistingAccount, result.Outcome);
        Assert.Empty(await _db.ExternalIdentities.ToListAsync());
    }

    [Fact]
    public async Task Link_RejectsAnIdentityOwnedByAnotherUser()
    {
        var first = new User { Email = "first@example.com", PasswordHash = "local-password" };
        var second = new User { Email = "second@example.com", PasswordHash = "local-password" };
        _db.Users.AddRange(first, second);
        await _db.SaveChangesAsync();
        var profile = Profile("provider@example.com");
        Assert.Equal(ExternalAuthOutcome.Succeeded, await _service.LinkExternalAsync(first.Id, profile));

        var result = await _service.LinkExternalAsync(second.Id, profile);

        Assert.Equal(ExternalAuthOutcome.AlreadyLinked, result);
        Assert.Equal(first.Id, (await _db.ExternalIdentities.SingleAsync()).UserId);
    }

    [Fact]
    public async Task Unlink_RejectsRemovingTheOnlySignInMethod()
    {
        var result = await _service.SignInOrCreateExternalAsync(Profile("alice@example.com"));

        var unlink = await _service.UnlinkExternalAsync(result.UserId!.Value, "github");

        Assert.Equal(ExternalAuthOutcome.LastSignInMethod, unlink);
        Assert.Single(await _db.ExternalIdentities.ToListAsync());
    }

    [Fact]
    public async Task Unlink_AllowsRemovingAnExternalAccountWhenLocalPasswordExists()
    {
        var user = new User { Email = "alice@example.com", PasswordHash = "local-password" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        await _service.LinkExternalAsync(user.Id, Profile("provider@example.com"));

        var result = await _service.UnlinkExternalAsync(user.Id, "github");

        Assert.Equal(ExternalAuthOutcome.Succeeded, result);
        Assert.Empty(await _db.ExternalIdentities.ToListAsync());
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static ExternalProviderProfile Profile(string email) => new(
        "github",
        "github-user-1",
        email,
        "Alice",
        "provider-access-token",
        "provider-refresh-token",
        DateTimeOffset.UtcNow.AddHours(1),
        "read:user user:email");

    private sealed class TestDbContextFactory(SqliteConnection connection) : IDbContextFactory<AppDbContext>
    {
        private readonly DbContextOptions<AppDbContext> _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        public AppDbContext CreateDbContext() => new(_options);

        public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}