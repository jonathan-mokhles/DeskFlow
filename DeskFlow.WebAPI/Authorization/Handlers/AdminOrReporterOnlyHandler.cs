using DeskFlow.Core.Authorization.Requirements;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace DeskFlow.Core.Authorization.Handlers
{
    public class AdminOrReporterOnlyHandler : AuthorizationHandler<AdminOrReporterOnlyRequirement, int>
    {
        private readonly ITicketRepository _ticketRepository;

        public AdminOrReporterOnlyHandler(ITicketRepository ticketRepository)
        {
            _ticketRepository = ticketRepository;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminOrReporterOnlyRequirement requirement, int resource)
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

            string userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (ticket.ReportedById == userId)
            {
                context.Succeed(requirement);
            }

            return;
        }
    }
}
