using OCID.Infrastructure.Entities;
using OCID.Infrastructure.Repositories;

namespace OCID.Infrastructure.Tests.Repositories;

public sealed class PasskeyRepositoryTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private PasskeyRepository Repository() => new(_database.CreateContext());

    private User SeedUser(string email)
    {
        using var db = _database.CreateContext();
        var user = new User { Email = email, PasswordHash = string.Empty };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    private static UserPasskey NewPasskey(Guid userId, byte[] credentialId, string name = "Mac",
        DateTimeOffset? createdAt = null) => new()
    {
        UserId = userId,
        CredentialId = credentialId,
        PublicKey = [9, 9, 9],
        SignCount = 3,
        Name = name,
        CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
    };

    [Fact]
    public async Task AddAsync_then_GetByCredentialIdAsync_returns_the_passkey_with_its_user()
    {
        var user = SeedUser("issam@example.com");

        Assert.True(await Repository().AddAsync(NewPasskey(user.Id, [1, 2, 3])));

        var found = await Repository().GetByCredentialIdAsync([1, 2, 3]);
        Assert.NotNull(found);
        Assert.Equal(user.Id, found.UserId);
        Assert.Equal("issam@example.com", found.User.Email);
        Assert.Equal(new byte[] { 9, 9, 9 }, found.PublicKey);
    }

    [Fact]
    public async Task GetByCredentialIdAsync_returns_null_for_an_unknown_credential()
    {
        Assert.Null(await Repository().GetByCredentialIdAsync([4, 5, 6]));
    }

    [Fact]
    public async Task AddAsync_returns_false_when_the_credential_id_is_already_registered()
    {
        var first = SeedUser("a@example.com");
        var second = SeedUser("b@example.com");
        await Repository().AddAsync(NewPasskey(first.Id, [1, 2, 3]));

        Assert.False(await Repository().AddAsync(NewPasskey(second.Id, [1, 2, 3])));

        using var db = _database.CreateContext();
        Assert.Single(db.UserPasskeys);
    }

    [Fact]
    public async Task CredentialIdExistsAsync_reflects_registered_credentials()
    {
        var user = SeedUser("issam@example.com");
        await Repository().AddAsync(NewPasskey(user.Id, [1, 2, 3]));

        Assert.True(await Repository().CredentialIdExistsAsync([1, 2, 3]));
        Assert.False(await Repository().CredentialIdExistsAsync([3, 2, 1]));
    }

    [Fact]
    public async Task ListByUserAsync_returns_only_the_users_passkeys_newest_first()
    {
        var user = SeedUser("issam@example.com");
        var other = SeedUser("other@example.com");
        var now = DateTimeOffset.UtcNow;
        await Repository().AddAsync(NewPasskey(user.Id, [1], "Old", now.AddDays(-2)));
        await Repository().AddAsync(NewPasskey(user.Id, [2], "New", now));
        await Repository().AddAsync(NewPasskey(other.Id, [3], "Other", now));

        var passkeys = await Repository().ListByUserAsync(user.Id);

        Assert.Equal(["New", "Old"], passkeys.Select(p => p.Name));
    }

    [Fact]
    public async Task RecordUseAsync_updates_counter_backup_state_and_last_use()
    {
        var user = SeedUser("issam@example.com");
        var passkey = NewPasskey(user.Id, [1, 2, 3]);
        await Repository().AddAsync(passkey);
        var usedAt = DateTimeOffset.UtcNow;

        await Repository().RecordUseAsync(passkey.Id, 42, true, usedAt);

        var stored = await Repository().GetByCredentialIdAsync([1, 2, 3]);
        Assert.NotNull(stored);
        Assert.Equal(42, stored.SignCount);
        Assert.True(stored.IsBackedUp);
        Assert.Equal(usedAt, stored.LastUsedAt);
    }

    [Fact]
    public async Task RecordUseAsync_ignores_an_unknown_passkey()
    {
        await Repository().RecordUseAsync(Guid.NewGuid(), 1, false, DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task DeleteAsync_removes_only_a_passkey_owned_by_the_user()
    {
        var owner = SeedUser("owner@example.com");
        var intruder = SeedUser("intruder@example.com");
        var passkey = NewPasskey(owner.Id, [1, 2, 3]);
        await Repository().AddAsync(passkey);

        Assert.False(await Repository().DeleteAsync(intruder.Id, passkey.Id));
        Assert.True(await Repository().CredentialIdExistsAsync([1, 2, 3]));

        Assert.True(await Repository().DeleteAsync(owner.Id, passkey.Id));
        Assert.False(await Repository().CredentialIdExistsAsync([1, 2, 3]));
    }

    [Fact]
    public async Task Deleting_a_user_deletes_their_passkeys()
    {
        var user = SeedUser("issam@example.com");
        await Repository().AddAsync(NewPasskey(user.Id, [1, 2, 3]));

        using (var db = _database.CreateContext())
        {
            db.Users.Remove(db.Users.Single(u => u.Id == user.Id));
            db.SaveChanges();
        }

        Assert.False(await Repository().CredentialIdExistsAsync([1, 2, 3]));
    }
}
