using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using MoviesApi.DTOs;

namespace MoviesApi.Security;

public static class AccessPolicies
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";
    public const string AdminOnly = "AdminOnly";
    public const string RentalOwner = "RentalOwner";
    public const string LoginLimit = "LoginLimit";

    public static int? UserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue("sub"), out var id) && id > 0 ? id : null;
}

public sealed class RentalOwnerRequirement : IAuthorizationRequirement;

public sealed class RentalOwnerHandler : AuthorizationHandler<RentalOwnerRequirement, RentalDTO>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        RentalOwnerRequirement requirement, RentalDTO rental)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            (context.User.IsInRole(AccessPolicies.AdminRole) ||
                context.User.UserId() is int userId && rental.OwnerId == userId))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
