using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.DTOs.UsersDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.WebAPI.Authorization.Requirements;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace DeskFlow.WebAPI.Authorization.Handlers
{
    public class AdminOrSelfHandler : AuthorizationHandler<AdminOrSelfRequirement, UserResponseDTO>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminOrSelfRequirement requirement, UserResponseDTO resource)
        {
            string userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            if (context.User.IsInRole(nameof(RoleEnum.Admin)) ||
                (context.User.IsInRole(nameof(RoleEnum.User)) && userId == resource.Id))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
