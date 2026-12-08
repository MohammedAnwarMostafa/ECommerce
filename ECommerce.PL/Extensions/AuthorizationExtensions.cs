using ECommerce.DAL.Identity;

namespace ECommerce.PL.Extensions;

public static class AuthorizationExtensions
{
    public const string ManageCatalog = "ManageCatalog";
    public const string ManageInventory = "ManageInventory";
    public const string ManageOrders = "ManageOrders";
    public const string ManageUsers = "ManageUsers";
    public const string AccessCustomerResources = "AccessCustomerResources";
    public const string AccessAdminArea = "AccessAdminArea";

    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(ManageCatalog, policy => policy.RequireRole(IdentitySeed.AdminRole));
            options.AddPolicy(ManageInventory, policy => policy.RequireRole(IdentitySeed.AdminRole));
            options.AddPolicy(ManageOrders, policy => policy.RequireRole(IdentitySeed.AdminRole));
            options.AddPolicy(ManageUsers, policy => policy.RequireRole(IdentitySeed.AdminRole));
            options.AddPolicy(AccessAdminArea, policy => policy.RequireRole(IdentitySeed.AdminRole));
            options.AddPolicy(AccessCustomerResources, policy => policy.RequireRole(IdentitySeed.CustomerRole));
        });

        return services;
    }
}
