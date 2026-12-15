using DeskFlow.Core.Enums;

namespace DeskFlow.Core.Domain.Rules
{
    public static class PriorityCalculationRules
    {
        // Impact rows from Low to High; urgency columns from Low to High.
        // The resulting rows are Low/Low/Medium, Low/Medium/High, Medium/High/Critical.
        public static TicketPriority Calculate(TicketImpact impact, TicketUrgency urgency)
        {
            return (impact, urgency) switch
            {
                (TicketImpact.High, TicketUrgency.High) => TicketPriority.Critical,
                (TicketImpact.High, TicketUrgency.Medium) or (TicketImpact.Medium, TicketUrgency.High) => TicketPriority.High,
                (TicketImpact.High, TicketUrgency.Low) or
                (TicketImpact.Medium, TicketUrgency.Medium) => TicketPriority.Medium,
                (TicketImpact.Medium, TicketUrgency.Low) or
                (TicketImpact.Low, TicketUrgency.Medium) or
                (TicketImpact.Low, TicketUrgency.Low) => TicketPriority.Low,
                (TicketImpact.Low, TicketUrgency.High) => TicketPriority.Medium,
                _ => throw new ArgumentOutOfRangeException(nameof(impact), "Impact and urgency must be valid values.")
            };
        }
    }
}
