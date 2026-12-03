using OCID.Application.Common;
using OCID.Application.Services;
using OCID.Application.Tests.Fakes;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Role;
using OCID.Infrastructure.Exceptions;

namespace OCID.Application.Tests.Roles;

public class RoleServiceTests
{
    private readonly FakeRoleRepository _repo = new();
    private readonly RoleService _service;

    public RoleServiceTests() => _service = new RoleService(_repo);

    // ---------- QueryAsync ----------

    [Fact]
    public async Task Query_ReturnsPagedRolesSortedByName_WithSortedScopeNames()
    {
        var read = _repo.AddScope("users:read");
        var openid = _repo.AddScope("openid");
        _repo.AddRole("support", "Support", read, openid);
        _repo.AddRole("admin", "Administration");

        var page = await _service.QueryAsync(new PageQuery());

        Assert.Equal(2, page.Total);
        Assert.Equal(new[] { "admin", "support" }, page.Items.Select(r => r.Name).ToArray());
        Assert.Equal(new[] { "openid", "users:read" }, page.Items[1].Scopes.ToArray());
        Assert.Equal(0, page.Skip);
        Assert.Equal(PageQuery.DefaultTake, page.Take);
    }

    [Fact]
    public async Task Query_TrimsSearchText_AndFiltersOnNameOrDescription()
    {
        _repo.AddRole("admin", "Administration");
        _repo.AddRole("support", "Helps the admin team");
        _repo.AddRole("user", "Standard account");

        var page = await _service.QueryAsync(new PageQuery(q: "  ADMIN  "));

        Assert.Equal("ADMIN", _repo.LastSearch);
        Assert.Equal(2, page.Total);
        Assert.Equal(new[] { "admin", "support" }, page.Items.Select(r => r.Name).ToArray());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Query_TreatsBlankSearchAsNoFilter(string? q)
    {
        _repo.AddRole("admin");
        _repo.AddRole("user");

        var page = await _service.QueryAsync(new PageQuery(q: q));

        Assert.Null(_repo.LastSearch);
        Assert.Equal(2, page.Total);
    }

    [Fact]
    public async Task Query_AppliesSkipAndTake_AndReportsTotalOfAllPages()
    {
        foreach (var name in new[] { "a", "b", "c", "d", "e" }) _repo.AddRole(name);

        var page = await _service.QueryAsync(new PageQuery(skip: 1, take: 2));

        Assert.Equal(5, page.Total);
        Assert.Equal(new[] { "b", "c" }, page.Items.Select(r => r.Name).ToArray());
        Assert.Equal(1, page.Skip);
        Assert.Equal(2, page.Take);
    }

    // ---------- GetAsync ----------

    [Fact]
    public async Task Get_ReturnsRole_WhenItExists()
    {
        var scope = _repo.AddScope("openid");
        var role = _repo.AddRole("user", "Standard", scope);

        var result = await _service.GetAsync(role.Id);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal(new RoleDto(role.Id, "user", "Standard", ["openid"]), result.Value, RoleDtoComparer.Instance);
    }

    [Fact]
    public async Task Get_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        var result = await _service.GetAsync(Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Null(result.Value);
        Assert.NotNull(result.Error);
    }

    // ---------- CreateAsync ----------

    [Fact]
    public async Task Create_PersistsRole_TrimsNameAndDescription_AndLinksScopes()
    {
        _repo.AddScope("openid");
        _repo.AddScope("email");

        var result = await _service.CreateAsync(new SaveRoleRequest
        {
            Name = "  editor ",
            Description = "  Can edit  ",
            Scopes = ["openid", "email"],
        });

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Equal("editor", result.Value!.Name);
        Assert.Equal("Can edit", result.Value.Description);
        Assert.Equal(new[] { "email", "openid" }, result.Value.Scopes.ToArray());
        Assert.Single(_repo.Roles);
    }

    [Fact]
    public async Task Create_WithoutScopes_CreatesRoleWithNoScope()
    {
        var result = await _service.CreateAsync(new SaveRoleRequest { Name = "empty" });

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Empty(result.Value!.Scopes);
    }

    [Fact]
    public async Task Create_TurnsBlankDescriptionIntoNull()
    {
        var result = await _service.CreateAsync(new SaveRoleRequest { Name = "x", Description = "   " });

        Assert.Null(result.Value!.Description);
    }

    [Fact]
    public async Task Create_IgnoresBlankAndDuplicateScopeNames()
    {
        _repo.AddScope("openid");

        var result = await _service.CreateAsync(new SaveRoleRequest
        {
            Name = "x",
            Scopes = ["openid", " openid ", "", "  "],
        });

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Equal(new[] { "openid" }, result.Value!.Scopes.ToArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_ReturnsInvalid_WhenNameIsBlank(string name)
    {
        var result = await _service.CreateAsync(new SaveRoleRequest { Name = name });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Empty(_repo.Roles);
    }

    [Fact]
    public async Task Create_ReturnsInvalid_WhenNameOrDescriptionTooLong()
    {
        var longName = await _service.CreateAsync(new SaveRoleRequest { Name = new string('n', 101) });
        var longDescription = await _service.CreateAsync(
            new SaveRoleRequest { Name = "ok", Description = new string('d', 501) });

        Assert.Equal(ResultStatus.Invalid, longName.Status);
        Assert.Equal(ResultStatus.Invalid, longDescription.Status);
        Assert.Empty(_repo.Roles);
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenNameAlreadyExists()
    {
        _repo.AddRole("admin");

        var result = await _service.CreateAsync(new SaveRoleRequest { Name = " admin " });

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal("A role named 'admin' already exists.", result.Error);
        Assert.Single(_repo.Roles);
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenRepositoryReportsNameUniqueConstraintRace()
    {
        _repo.AddException = new ConflictException("A role named 'admin' already exists.");

        var result = await _service.CreateAsync(new SaveRoleRequest { Name = "admin" });

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal("A role named 'admin' already exists.", result.Error);
        Assert.Empty(_repo.Roles);
    }

    [Fact]
    public async Task Create_ReturnsInvalid_AndNamesTheUnknownScopes()
    {
        _repo.AddScope("openid");

        var result = await _service.CreateAsync(new SaveRoleRequest
        {
            Name = "x",
            Scopes = ["openid", "nope:read", "nope:write"],
        });

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Contains("nope:read", result.Error);
        Assert.Contains("nope:write", result.Error);
        Assert.DoesNotContain("openid", result.Error);
        Assert.Empty(_repo.Roles);
    }

    // ---------- UpdateAsync ----------

    [Fact]
    public async Task Update_ReplacesNameDescriptionAndScopes()
    {
        var openid = _repo.AddScope("openid");
        _repo.AddScope("email");
        var role = _repo.AddRole("old", "Old description", openid);

        var result = await _service.UpdateAsync(role.Id, new SaveRoleRequest
        {
            Name = "new",
            Description = "New description",
            Scopes = ["email"],
        });

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal("new", result.Value!.Name);
        Assert.Equal("New description", result.Value.Description);
        Assert.Equal(new[] { "email" }, result.Value.Scopes.ToArray());
    }

    [Fact]
    public async Task Update_AllowsKeepingTheSameName()
    {
        var role = _repo.AddRole("admin", "Before");

        var result = await _service.UpdateAsync(role.Id, new SaveRoleRequest { Name = "admin", Description = "After" });

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal("After", result.Value!.Description);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        var result = await _service.UpdateAsync(Guid.NewGuid(), new SaveRoleRequest { Name = "x" });

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Update_ReturnsConflict_WhenNameBelongsToAnotherRole()
    {
        _repo.AddRole("admin");
        var other = _repo.AddRole("support");

        var result = await _service.UpdateAsync(other.Id, new SaveRoleRequest { Name = "admin" });

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal("A role named 'admin' already exists.", result.Error);
        Assert.Equal("support", other.Name);
    }

    [Fact]
    public async Task Update_ReturnsConflict_WhenRepositoryReportsNameUniqueConstraintRace()
    {
        var role = _repo.AddRole("support");
        _repo.UpdateException = new ConflictException("A role named 'admin' already exists.");

        var result = await _service.UpdateAsync(role.Id, new SaveRoleRequest { Name = "admin" });

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal("A role named 'admin' already exists.", result.Error);
        Assert.Equal("support", role.Name);
    }

    [Fact]
    public async Task Update_ReturnsInvalid_WhenNameIsBlank_OrScopeIsUnknown()
    {
        var role = _repo.AddRole("admin");

        var blank = await _service.UpdateAsync(role.Id, new SaveRoleRequest { Name = " " });
        var unknown = await _service.UpdateAsync(role.Id, new SaveRoleRequest { Name = "admin", Scopes = ["nope"] });

        Assert.Equal(ResultStatus.Invalid, blank.Status);
        Assert.Equal(ResultStatus.Invalid, unknown.Status);
        Assert.Empty(role.RoleScopes);
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task Delete_RemovesRole_WhenNoUserHoldsIt()
    {
        var role = _repo.AddRole("temp");

        var result = await _service.DeleteAsync(role.Id);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Empty(_repo.Roles);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenRoleDoesNotExist()
    {
        var result = await _service.DeleteAsync(Guid.NewGuid());

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Delete_ReturnsConflict_AndKeepsRole_WhenStillAssignedToUsers()
    {
        var role = _repo.AddRole("admin");
        _repo.RolesWithUsers.Add(role.Id);

        var result = await _service.DeleteAsync(role.Id);

        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Single(_repo.Roles);
    }

    /// <summary>Compare deux <see cref="RoleDto"/> par valeur, y compris la liste de scopes (un record compare les listes par référence).</summary>
    private sealed class RoleDtoComparer : IEqualityComparer<RoleDto?>
    {
        public static readonly RoleDtoComparer Instance = new();

        public bool Equals(RoleDto? x, RoleDto? y) =>
            x is not null && y is not null
            && x.Id == y.Id && x.Name == y.Name && x.Description == y.Description
            && x.Scopes.SequenceEqual(y.Scopes);

        public int GetHashCode(RoleDto? obj) => obj?.Id.GetHashCode() ?? 0;
    }
}