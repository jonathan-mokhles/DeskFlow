using DeskFlow.Core.Authorization.Requirements;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace DeskFlow.Core.Authorization.Handlers
{
    public class AdminOrTechnicianHandler : AuthorizationHandler<AdminOrTechnicianRequirement, int>
    {
        private readonly ITicketRepository _ticketRepository;

        public AdminOrTechnicianHandler(ITicketRepository ticketRepository)
        {
            _ticketRepository = ticketRepository;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminOrTechnicianRequirement requirement, int resource)
        {
            var ticket = await _ticketRepository.GetTicketAsync(resource);
            if (ticket == null)
            {
                return;
            }

            if (context.User.IsInRole(nameof(RoleEnum.Admin)))
            {
                context.Succeed(requirement);
                return;
            }

            int departmentId = int.TryParse(context.User.FindFirstValue("DeptId"), out var value) ? value : 0;
            if (context.User.IsInRole(nameof(RoleEnum.Technician)) && departmentId == ticket.DepartmentId)
            {
                context.Succeed(requirement);
            }
        }
    }
}
