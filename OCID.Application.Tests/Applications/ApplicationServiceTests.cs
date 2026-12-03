using OCID.Application.Common;
using OCID.Application.Services;
using OCID.Application.Tests.Fakes;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Applications;
using OCID.Infrastructure.Exceptions;
using OCID.Infrastructure.Security;

namespace OCID.Application.Tests.Applications;

public class ApplicationServiceTests
{
    private readonly FakeApplicationRepository _repo = new();
    private readonly ApplicationService _service;

    // Hachage factice : PBKDF2 à 600 000 itérations ralentirait inutilement chaque test.
    public ApplicationServiceTests() => _service = new ApplicationService(_repo, secret => $"hashed:{secret}");

    // ---------- QueryAsync ----------

    [Fact]
    public async Task Query_ReturnsPagedApplicationsSortedByName_WithSortedScopesAndUris()
    {
        var openid = _repo.AddScope("openid");
        var email = _repo.AddScope("email");
        _repo.AddApplication("zeta", redirectUris: ["https://z.example/b", "https://z.example/a"], scopes: [openid, email]);
        _repo.AddApplication("alpha");

        var page = await _service.QueryAsync(new PageQuery());

        Assert.Equal(2, page.Total);
        Assert.Equal(new[] { "alpha", "zeta" }, page.Items.Select(a => a.Name).ToArray());
        Assert.Equal(new[] { "email", "openid" }, page.Items[1].Scopes.ToArray());
        Assert.Equal(new[] { "https://z.example/a", "https://z.example/b" }, page.Items[1].RedirectUris.ToArray());
    }

    [Fact]
    public async Task Query_TrimsSearch_AndTreatsBlankAsNoFilter()
    {
        _repo.AddApplication("Admin Dashboard");
        _repo.AddApplication("CRM");

        var filtered = await _service.QueryAsync(new PageQuery(q: "  admin "));
        Assert.Equal("admin", _repo.LastSearch);
        Assert.Equal(1, filtered.Total);

        var all = await _service.QueryAsync(new PageQuery(q: "   "));
        Assert.Null(_repo.LastSearch);
        Assert.Equal(2, all.Total);
    }

    [Fact]
    public async Task Query_AppliesSkipAndTake()
    {
        foreach (var name in new[] { "a", "b", "c", "d" }) _repo.AddApplication(name);

        var page = await _service.QueryAsync(new PageQuery(skip: 1, take: 2));

        Assert.Equal(4, page.Total);
        Assert.Equal(new[] { "b", "c" }, page.Items.Select(a => a.Name).ToArray());
    }

    // ---------- GetAsync ----------

    [Fact]
    public async Task Get_ReturnsApplication_WithoutExposingTheSecretHash()
    {
        var app = _repo.AddApplication("crm", secretHash: "hashed:x");

        var result = await _service.GetAsync(app.Id);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal(app.ClientId, result.Value!.ClientId);
        Assert.True(result.Value.IsConfidential);
        Assert.DoesNotContain("hashed", result.Value.ToString());
    }

    [Fact]
    public async Task Get_ReturnsNotFound_WhenMissing()
    {
        var result = await _service.GetAsync(Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Null(result.Value);
    }

    // ---------- CreateAsync ----------

    [Fact]
    public async Task Create_ConfidentialClient_GeneratesClientIdAndSecret_AndStoresOnlyTheHash()
    {
        _repo.AddScope("openid");

        var result = await _service.CreateAsync(new CreateApplicationRequest
        {
            Name = "  CRM  ",
            IsConfidential = true,
            IsFirstParty = true,
            RedirectUris = ["https://crm.example/callback"],
            Scopes = ["openid"],
        });

        Assert.Equal(ResultStatus.Created, result.Status);
        var (app, secret) = (result.Value!.Application, result.Value.ClientSecret);
        Assert.Equal("CRM", app.Name);
        Assert.True(app.IsConfidential);
        Assert.True(app.IsFirstParty);
        Assert.Matches("^[0-9a-f]{32}$", app.ClientId);
        Assert.Equal(new[] { "openid" }, app.Scopes.ToArray());
        Assert.Equal(new[] { "https://crm.example/callback" }, app.RedirectUris.ToArray());

        Assert.NotNull(secret);
        Assert.Equal(43, secret!.Length);
        Assert.Equal($"hashed:{secret}", _repo.Applications.Single().ClientSecretHash);
    }

    [Fact]
    public async Task Create_PublicClient_HasNoSecret()
    {
        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = "spa" });

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Null(result.Value!.ClientSecret);
        Assert.False(result.Value.Application.IsConfidential);
        Assert.Null(_repo.Applications.Single().ClientSecretHash);
    }

    [Fact]
    public async Task Create_GeneratesDistinctClientIdsAndSecrets()
    {
        var a = await _service.CreateAsync(new CreateApplicationRequest { Name = "a", IsConfidential = true });
        var b = await _service.CreateAsync(new CreateApplicationRequest { Name = "b", IsConfidential = true });

        Assert.NotEqual(a.Value!.Application.ClientId, b.Value!.Application.ClientId);
        Assert.NotEqual(a.Value.ClientSecret, b.Value.ClientSecret);
    }

    [Fact]
    public async Task Create_UsesPbkdf2ByDefault_SoTheSecretVerifiesAgainstTheStoredHash()
    {
        var service = new ApplicationService(_repo);

        var result = await service.CreateAsync(new CreateApplicationRequest { Name = "real", IsConfidential = true });

        var hash = _repo.Applications.Single().ClientSecretHash!;
        Assert.StartsWith("pbkdf2$sha256$", hash);
        Assert.True(PasswordHasher.Verify(result.Value!.ClientSecret!, hash));
    }

    [Fact]
    public async Task Create_TrimsAndDeduplicatesUrisAndScopes_IgnoringBlanks()
    {
        _repo.AddScope("openid");

        var result = await _service.CreateAsync(new CreateApplicationRequest
        {
            Name = "x",
            RedirectUris = ["https://a.example/cb", " https://a.example/cb ", "", "  "],
            Scopes = ["openid", " openid ", " "],
        });

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Equal(new[] { "https://a.example/cb" }, result.Value!.Application.RedirectUris.ToArray());
        Assert.Equal(new[] { "openid" }, result.Value.Application.Scopes.ToArray());
    }

    [Theory]
    [InlineData("http://localhost:3000/callback")]
    [InlineData("http://127.0.0.1:8080/cb")]
    [InlineData("http://[::1]/cb")]
    [InlineData("https://app.example.com/cb?tenant=1")]
    public async Task Create_AcceptsHttpsAndLoopbackHttpRedirectUris(string uri)
    {
        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = "x", RedirectUris = [uri] });

        Assert.Equal(ResultStatus.Created, result.Status);
    }

    [Theory]
    [InlineData("http://app.example.com/cb")]          // http hors loopback
    [InlineData("https://app.example.com/cb#frag")]    // fragment interdit (RFC 6749 §3.1.2)
    [InlineData("/relative/callback")]                 // URI relative
    [InlineData("not a uri")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://files.example.com/cb")]
    public async Task Create_RejectsInvalidRedirectUris_AndNamesThem(string uri)
    {
        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = "x", RedirectUris = [uri] });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Contains(uri, result.Error);
        Assert.Empty(_repo.Applications);
    }

    [Fact]
    public async Task Create_RejectsTooLongRedirectUri()
    {
        var uri = "https://a.example/" + new string('p', ApplicationService.MaxRedirectUriLength);

        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = "x", RedirectUris = [uri] });

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task Create_RejectsTooManyRedirectUris()
    {
        var uris = Enumerable.Range(0, ApplicationService.MaxRedirectUris + 1)
            .Select(i => $"https://a.example/cb{i}")
            .ToList();

        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = "x", RedirectUris = uris });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(_repo.Applications);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_ReturnsInvalid_WhenNameIsBlank(string name)
    {
        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = name });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(_repo.Applications);
    }

    [Fact]
    public async Task Create_ReturnsInvalid_WhenNameTooLong()
    {
        var result = await _service.CreateAsync(new CreateApplicationRequest
        {
            Name = new string('n', ApplicationService.MaxNameLength + 1),
        });

        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task Create_ReturnsInvalid_AndNamesTheUnknownScopes()
    {
        _repo.AddScope("openid");

        var result = await _service.CreateAsync(new CreateApplicationRequest
        {
            Name = "x",
            Scopes = ["openid", "nope:read"],
        });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Contains("nope:read", result.Error);
        Assert.DoesNotContain("openid", result.Error);
        Assert.Empty(_repo.Applications);
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenRepositoryReportsClientIdCollision()
    {
        _repo.AddException = new ConflictException("duplicate client id");

        var result = await _service.CreateAsync(new CreateApplicationRequest { Name = "x" });

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal("duplicate client id", result.Error);
    }

    // ---------- UpdateAsync ----------

    [Fact]
    public async Task Update_ReplacesNameFirstPartyUrisAndScopes_ButKeepsClientIdAndSecret()
    {
        var openid = _repo.AddScope("openid");
        _repo.AddScope("email");
        var app = _repo.AddApplication("old", "hashed:s", ["https://old.example/cb"], openid);
        var clientId = app.ClientId;

        var result = await _service.UpdateAsync(app.Id, new UpdateApplicationRequest
        {
            Name = " new ",
            IsFirstParty = true,
            RedirectUris = ["https://new.example/cb"],
            Scopes = ["email"],
        });

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal("new", result.Value!.Name);
        Assert.True(result.Value.IsFirstParty);
        Assert.Equal(clientId, result.Value.ClientId);
        Assert.True(result.Value.IsConfidential);
        Assert.Equal(new[] { "https://new.example/cb" }, result.Value.RedirectUris.ToArray());
        Assert.Equal(new[] { "email" }, result.Value.Scopes.ToArray());
        Assert.Equal("hashed:s", app.ClientSecretHash);
    }

    [Fact]
    public async Task Update_WithoutUrisOrScopes_ClearsThem()
    {
        var openid = _repo.AddScope("openid");
        var app = _repo.AddApplication("x", redirectUris: ["https://a.example/cb"], scopes: [openid]);

        var result = await _service.UpdateAsync(app.Id, new UpdateApplicationRequest { Name = "x" });

        Assert.Empty(result.Value!.RedirectUris);
        Assert.Empty(result.Value.Scopes);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenMissing()
    {
        var result = await _service.UpdateAsync(Guid.NewGuid(), new UpdateApplicationRequest { Name = "x" });

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenDeletedConcurrently()
    {
        var app = _repo.AddApplication("x");
        _repo.VanishOnWrite = true;

        var result = await _service.UpdateAsync(app.Id, new UpdateApplicationRequest { Name = "y" });

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Update_ReturnsConflict_WhenConcurrentWritesExhaustRetries()
    {
        var app = _repo.AddApplication("x");
        _repo.UpdateException = new ConflictException("modified concurrently");

        var result = await _service.UpdateAsync(app.Id, new UpdateApplicationRequest { Name = "y" });

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal("modified concurrently", result.Error);
    }

    [Fact]
    public async Task Update_ReturnsInvalid_ForBlankName_BadUri_OrUnknownScope_WithoutChangingAnything()
    {
        var app = _repo.AddApplication("keep", redirectUris: ["https://a.example/cb"]);

        var blank = await _service.UpdateAsync(app.Id, new UpdateApplicationRequest { Name = " " });
        var badUri = await _service.UpdateAsync(app.Id,
            new UpdateApplicationRequest { Name = "x", RedirectUris = ["http://evil.example/cb"] });
        var unknown = await _service.UpdateAsync(app.Id,
            new UpdateApplicationRequest { Name = "x", Scopes = ["nope"] });

        Assert.Equal(ResultStatus.Invalid, blank.Status);
        Assert.Equal(ResultStatus.Invalid, badUri.Status);
        Assert.Equal(ResultStatus.Invalid, unknown.Status);
        Assert.Equal("keep", app.Name);
        Assert.Equal("https://a.example/cb", app.RedirectUris.Single().Uri);
    }

    // ---------- RegenerateSecretAsync ----------

    [Fact]
    public async Task RegenerateSecret_ReplacesTheHash_AndReturnsTheNewSecretOnce()
    {
        var app = _repo.AddApplication("crm", secretHash: "hashed:old");

        var result = await _service.RegenerateSecretAsync(app.Id);

        Assert.Equal(ResultStatus.Ok, result.Status);
        var secret = result.Value!.ClientSecret!;
        Assert.NotEqual("old", secret);
        Assert.Equal($"hashed:{secret}", app.ClientSecretHash);
        Assert.Equal(app.Id, result.Value.Application.Id);
    }

    [Fact]
    public async Task RegenerateSecret_ReturnsConflict_ForPublicClient()
    {
        var app = _repo.AddApplication("spa");

        var result = await _service.RegenerateSecretAsync(app.Id);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Null(app.ClientSecretHash);
    }

    [Fact]
    public async Task RegenerateSecret_ReturnsNotFound_WhenMissing_OrDeletedConcurrently()
    {
        var missing = await _service.RegenerateSecretAsync(Guid.NewGuid());

        var app = _repo.AddApplication("crm", secretHash: "hashed:old");
        _repo.VanishOnWrite = true;
        var vanished = await _service.RegenerateSecretAsync(app.Id);

        Assert.Equal(ResultStatus.NotFound, missing.Status);
        Assert.Equal(ResultStatus.NotFound, vanished.Status);
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task Delete_RemovesApplication()
    {
        var app = _repo.AddApplication("temp");

        var result = await _service.DeleteAsync(app.Id);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Empty(_repo.Applications);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenMissing()
    {
        var result = await _service.DeleteAsync(Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }
}
