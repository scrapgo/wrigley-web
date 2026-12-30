using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ScrapGo.Core.Modules.Identity.Domain.Authorization;
using ScrapGo.Core.Modules.Identity.Domain.Features;
using ScrapGo.Core.Modules.Identity.Domain.Users;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Fixtures;

/// <summary>The full host with the real Identity permission engine, and a fake Quickbase.</summary>
public sealed class SuppliersSpecFixture : IdentitySpecFixture
{
    public FakeQuickbaseQueryService Quickbase { get; } = new();

    public FakeQuickbaseRecordWriter Writer { get; } = new();

    public FakeIdempotencyStore Idempotency { get; } = new();

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton<IQuickbaseQueryService>(Quickbase));
        services.Replace(ServiceDescriptor.Singleton<IQuickbaseRecordWriter>(Writer));
        services.Replace(ServiceDescriptor.Singleton<IIdempotencyStore>(Idempotency));
    }

    /// <summary>A token for someone who sees every supplier: a Site Admin (<c>suppliers.view_all</c>).</summary>
    public async Task<string> SeedSupplierReaderAsync()
    {
        var (uid, _) = await this.SeedSiteAdminAsync();
        return CreateToken(uid);
    }

    /// <summary>A token for an internal ScrapGo User (<c>suppliers.view_all</c> through <c>scrapgo_user</c>).</summary>
    public async Task<string> SeedScrapGoUserAsync()
    {
        var (uid, userId) = await this.SeedUserAsync($"staff-{Guid.NewGuid():N}@scrapgo.example", UserType.Internal);
        await this.AssignRoleAsync(userId, await RoleIdAsync(DefaultRoleNames.ScrapGoUser));
        return CreateToken(uid);
    }

    /// <summary>
    /// A token for an external user with the <c>user</c> role (<c>suppliers.view_own</c>),
    /// linked to <paramref name="supplierRecordIds"/> (possibly none).
    /// </summary>
    public async Task<string> SeedExternalSupplierUserAsync(params int[] supplierRecordIds)
    {
        var (uid, userId) = await this.SeedUserAsync($"seller-{Guid.NewGuid():N}@acme.example");
        DbContext.UserRoles.Add(UserRole.Assign(userId, await RoleIdAsync(DefaultRoleNames.User), UserType.External, null, DateTimeOffset.UtcNow));
        DbContext.UserSuppliers.AddRange(supplierRecordIds.Select(id => UserSupplier.Link(userId, id, null, DateTimeOffset.UtcNow)));
        await DbContext.SaveChangesAsync();
        EvictAccess();
        return CreateToken(uid);
    }

    /// <summary>
    /// A token for an internal ScrapGo User with Supplier editing turned on for them
    /// (<c>suppliers.edit_all</c>: the role holds it; the Targeted <c>supplier_edit</c> feature targets the user).
    /// </summary>
    public async Task<string> SeedSupplierEditorAsync()
    {
        var (uid, userId) = await this.SeedUserAsync($"editor-{Guid.NewGuid():N}@scrapgo.example", UserType.Internal);
        await this.AssignRoleAsync(userId, await RoleIdAsync(DefaultRoleNames.ScrapGoUser));
        await TargetSupplierEditAsync(userId);
        return CreateToken(uid);
    }

    /// <summary>
    /// A token for an external user linked to <paramref name="supplierRecordIds"/> with a spec role holding
    /// <c>suppliers.view_own</c> and <c>suppliers.edit_own</c> (no seeded role grants edit_own), Supplier editing targeted.
    /// </summary>
    public async Task<string> SeedExternalSupplierEditorAsync(params int[] supplierRecordIds)
    {
        var role = Role.Create($"editor_{Guid.NewGuid():N}", "Spec supplier editor", null, UserType.External, isSystem: false);
        DbContext.Roles.Add(role);
        await DbContext.SaveChangesAsync();
        var permissionIds = await DbContext.Permissions.AsNoTracking()
            .Where(p => p.Key == Permissions.SuppliersViewOwn || p.Key == Permissions.SuppliersEditOwn)
            .Select(p => p.Id)
            .ToListAsync();
        DbContext.RolePermissions.AddRange(permissionIds.Select(id => RolePermission.Create(role.Id, id)));

        var (uid, userId) = await this.SeedUserAsync($"seller-editor-{Guid.NewGuid():N}@acme.example");
        DbContext.UserRoles.Add(UserRole.Assign(userId, role.Id, UserType.External, null, DateTimeOffset.UtcNow));
        DbContext.UserSuppliers.AddRange(supplierRecordIds.Select(id => UserSupplier.Link(userId, id, null, DateTimeOffset.UtcNow)));
        await DbContext.SaveChangesAsync();
        await TargetSupplierEditAsync(userId);
        return CreateToken(uid);
    }

    public static string SuppliersPath(string suffix = "") => $"/api/suppliers{suffix}";

    private async Task TargetSupplierEditAsync(int userId)
    {
        var featureId = await DbContext.Features.AsNoTracking().Where(f => f.Key == FeatureKeys.SupplierEdit).Select(f => f.Id).SingleAsync();
        DbContext.FeatureTargets.Add(FeatureTarget.ForUser(featureId, userId));
        await DbContext.SaveChangesAsync();
        EvictAccess();
    }

    private Task<int> RoleIdAsync(string key) =>
        DbContext.Roles.AsNoTracking().Where(r => r.Key == key).Select(r => r.Id).SingleAsync();
}
