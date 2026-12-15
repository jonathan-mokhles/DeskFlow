using DeskFlow.Core.Authorization.Requirements;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace DeskFlow.Core.Authorization.Handlers
{
    public class AdminOrManagerOrReporterOrAssignedToHandler : AuthorizationHandler<AdminOrManagerOrReporterOrAssignedToRequirement, int>
    {
        private readonly ITicketRepository _ticketRepository;
        public AdminOrManagerOrReporterOrAssignedToHandler(ITicketRepository ticketRepository)
        {
            _ticketRepository = ticketRepository;
        }
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminOrManagerOrReporterOrAssignedToRequirement requirement, int resource)
        {
            var ticket = await _ticketRepository.GetTicketAsync(resource);
            if (ticket == null)
            {
                return;
            }

            string role = context.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            if (role == nameof(RoleEnum.Admin))
            {
                context.Succeed(requirement);
                return;
            }

            if (ticket.AssignedToId == null)
            {
                return;
            }

            string userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            int deptId = int.Parse(context.User.FindFirstValue("DeptId")!);

            if (ticket.AssignedToId == userId || ticket.ReportedById == userId)
            {
                context.Succeed(requirement);
            }

            if (role == nameof(RoleEnum.Manager) && deptId == ticket.DepartmentId)
            {
                context.Succeed(requirement);
            }
        }
    }
}
