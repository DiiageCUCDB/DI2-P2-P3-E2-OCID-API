using Microsoft.Extensions.Options;
using OCID.Redis.Client;
using OCID.Redis.Configuration;
using StackExchange.Redis;

namespace OCID.Redis.Tests;

public class RedisClientTests
{
    private readonly RedisOptions _options = new() { KeyPrefix = "test:" };
    private readonly List<(string Name, object?[] Arguments)> _calls = [];

    private RedisClient CreateSut(RedisValue? stringGetResult = null, bool stringSetResult = true)
    {
        var database = TestDispatchProxy.Create<IDatabase>((method, arguments) =>
        {
            _calls.Add((method.Name, arguments));
            return method.Name switch
            {
                nameof(IDatabase.StringGetAsync) => Task.FromResult(stringGetResult ?? RedisValue.Null),
                nameof(IDatabase.StringSetAsync) => Task.FromResult(stringSetResult),
                _ => throw new NotSupportedException($"Unexpected Redis call: {method.Name}"),
            };
        });
        var connection = TestDispatchProxy.Create<IConnectionMultiplexer>((method, _) =>
            method.Name == nameof(IConnectionMultiplexer.GetDatabase)
                ? database
                : throw new NotSupportedException($"Unexpected Redis connection call: {method.Name}"));
        return new RedisClient(connection, Options.Create(_options));
    }

    private sealed record Sample(string Name, int Age);

    [Fact]
    public async Task GetStringAsync_PrefixesKey_AndReturnsValue()
    {
        var result = await CreateSut("bar").GetStringAsync("foo");

        Assert.Equal("bar", result);
        Assert.Equal((RedisKey)"test:foo", (RedisKey)_calls.Single().Arguments[0]!);
    }

    [Fact]
    public async Task GetStringAsync_ReturnsNull_WhenKeyMissing()
    {
        Assert.Null(await CreateSut().GetStringAsync("missing"));
    }

    [Fact]
    public async Task GetAsync_DeserializesJson()
    {
        var result = await CreateSut("{\"name\":\"Ada\",\"age\":36}").GetAsync<Sample>("user");

        Assert.Equal(new Sample("Ada", 36), result);
    }

    [Fact]
    public async Task GetAsync_ReturnsDefault_WhenKeyMissing()
    {
        Assert.Null(await CreateSut().GetAsync<Sample>("missing"));
    }

    [Fact]
    public async Task SetStringAsync_UsesDefaultExpiry_WhenNoneGiven()
    {
        _options.DefaultExpiry = TimeSpan.FromMinutes(5);
        await CreateSut().SetStringAsync("k", "v");

        var call = Assert.Single(_calls);
        Assert.Equal((RedisKey)"test:k", (RedisKey)call.Arguments[0]!);
        Assert.Equal((RedisValue)"v", (RedisValue)call.Arguments[1]!);
        Assert.Equal(TimeSpan.FromMinutes(5), (TimeSpan?)call.Arguments[2]);
        Assert.Equal(When.Always, (When)call.Arguments[3]!);
    }

    [Fact]
    public async Task SetStringAsync_ExplicitExpiry_OverridesDefault()
    {
        _options.DefaultExpiry = TimeSpan.FromMinutes(5);
        await CreateSut().SetStringAsync("k", "v", TimeSpan.FromSeconds(30));

        var call = Assert.Single(_calls);
        Assert.Equal((RedisKey)"test:k", (RedisKey)call.Arguments[0]!);
        Assert.Equal(TimeSpan.FromSeconds(30), (TimeSpan?)call.Arguments[2]);
        Assert.Equal(When.Always, (When)call.Arguments[3]!);
    }

    [Fact]
    public async Task SetIfNotExistsAsync_UsesNotExistsCondition()
    {
        var written = await CreateSut().SetIfNotExistsAsync("lock", "x", TimeSpan.FromSeconds(10));

        Assert.True(written);
        var call = Assert.Single(_calls);
        Assert.Equal((RedisKey)"test:lock", (RedisKey)call.Arguments[0]!);
        Assert.Equal(TimeSpan.FromSeconds(10), (TimeSpan?)call.Arguments[2]);
        Assert.Equal(When.NotExists, (When)call.Arguments[3]!);
    }

    [Fact]
    public async Task GetOrSetAsync_DoesNotCallFactory_WhenCached()
    {
        var called = false;

        var result = await CreateSut("{\"name\":\"Ada\",\"age\":36}").GetOrSetAsync("user", () =>
        {
            called = true;
            return Task.FromResult(new Sample("Other", 1));
        });

        Assert.False(called);
        Assert.Equal(new Sample("Ada", 36), result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyKey_Throws(string key)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => CreateSut().GetStringAsync(key));
    }
}
