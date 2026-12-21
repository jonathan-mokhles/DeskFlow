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
    public class TicketParticipantHandler : AuthorizationHandler<TicketParticipantRequirement, int>
    {
        private readonly ITicketRepository _ticketRepository;
        private readonly ISupportGroupRepository _supportGroupRepository;

        public TicketParticipantHandler(ITicketRepository ticketRepository, ISupportGroupRepository supportGroupRepository)
        {
            _ticketRepository = ticketRepository;
            _supportGroupRepository = supportGroupRepository;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, TicketParticipantRequirement requirement, int resource)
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

            string userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            if (context.User.IsInRole(nameof(RoleEnum.Agent)))
            {
                if (ticket.SupportGroupId.HasValue &&
                    await _supportGroupRepository.IsMemberAsync(userId, ticket.SupportGroupId.Value))
                {
                    context.Succeed(requirement);
                }
                return;
            }

            if (ticket.AssignedToId == userId || ticket.ReportedById == userId)
            {
                context.Succeed(requirement);
            }
        }
    }
}
