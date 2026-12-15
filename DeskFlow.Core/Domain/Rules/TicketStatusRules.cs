using DeskFlow.Core.Enums;

namespace DeskFlow.Core.Domain.Rules
{
    public static class TicketStatusRules
    {
        private static readonly IReadOnlyList<TransitionRule> IncidentRules = new[]
        {
            new TransitionRule { From = TicketStatus.Open, To = TicketStatus.InProgress, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.InProgress, To = TicketStatus.Resolved, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.InProgress, To = TicketStatus.OnHold, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.OnHold, To = TicketStatus.InProgress, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.Resolved, To = TicketStatus.Closed, Role = RoleEnum.User }
        };

        private static readonly IReadOnlyList<TransitionRule> ServiceRequestRules = new[]
        {
            new TransitionRule { From = TicketStatus.Approval, To = TicketStatus.Open, Role = RoleEnum.Manager },
            new TransitionRule { From = TicketStatus.Approval, To = TicketStatus.Canceled, Role = RoleEnum.Manager },
            new TransitionRule { From = TicketStatus.Open, To = TicketStatus.InProgress, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.InProgress, To = TicketStatus.Resolved, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.InProgress, To = TicketStatus.OnHold, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.OnHold, To = TicketStatus.InProgress, Role = RoleEnum.Technician },
            new TransitionRule { From = TicketStatus.Resolved, To = TicketStatus.Closed, Role = RoleEnum.User }
        };

        public static bool IsAllowed(TicketTypeEnum type, TicketStatus from, TicketStatus to, RoleEnum role)
        {
            IReadOnlyList<TransitionRule> rules = type switch
            {
                TicketTypeEnum.Incident => IncidentRules,
                TicketTypeEnum.ServiceRequest => ServiceRequestRules,
                _ => Array.Empty<TransitionRule>()
            };

            return rules.Any(rule => rule.From == from && rule.To == to && rule.Role == role);
        }
    }
}
