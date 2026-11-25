using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Common.Auth;

// One policy per role; each policy name matches the role value carried in the token.
public static class AuthPolicies
{
    public const string RoleClaimType = "role";

    public const string Student = nameof(UserRole.Student);
    public const string CanteenAdmin = nameof(UserRole.CanteenAdmin);
    public const string KitchenStaff = nameof(UserRole.KitchenStaff);
}
