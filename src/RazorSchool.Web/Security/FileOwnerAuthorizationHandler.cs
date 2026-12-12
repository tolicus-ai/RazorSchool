using Microsoft.AspNetCore.Authorization;
using RazorSchool.Web.Models;

namespace RazorSchool.Web.Security;

/// <summary>
/// A requirement is just a marker: "the user must be allowed to manage this file".
/// The decision is made by <see cref="FileOwnerAuthorizationHandler"/>.
/// </summary>
public sealed class FileOwnerRequirement : IAuthorizationRequirement;

/// <summary>
/// Resource-based authorization. A folder convention can only say "members may open this page";
/// whether a member may download <i>this particular file</i> depends on data loaded at runtime,
/// so the page calls <c>IAuthorizationService.AuthorizeAsync(User, file, Policies.FileOwner)</c>.
/// </summary>
public sealed class FileOwnerAuthorizationHandler
    : AuthorizationHandler<FileOwnerRequirement, StoredFile>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        FileOwnerRequirement requirement,
        StoredFile resource)
    {
        if (!context.User.IsSignedIn())
        {
            return Task.CompletedTask;
        }

        var isOwner = resource.OwnerId == context.User.GetRequiredUserId();
        if (isOwner || context.User.IsInRole(Roles.Admin))
        {
            context.Succeed(requirement);
        }

        // Not calling Succeed means "no opinion": the request is denied
        // unless another handler succeeds.
        return Task.CompletedTask;
    }
}
