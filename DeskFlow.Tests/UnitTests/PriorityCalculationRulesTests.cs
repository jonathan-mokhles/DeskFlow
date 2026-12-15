using DeskFlow.Core.Domain.Rules;
using DeskFlow.Core.Enums;
using FluentAssertions;

namespace DeskFlow.Tests.UnitTests
{
    public class PriorityCalculationRulesTests
    {
        [Theory]
        [InlineData(TicketImpact.Low, TicketUrgency.Low, TicketPriority.Low)]
        [InlineData(TicketImpact.Low, TicketUrgency.Medium, TicketPriority.Low)]
        [InlineData(TicketImpact.Low, TicketUrgency.High, TicketPriority.Medium)]
        [InlineData(TicketImpact.Medium, TicketUrgency.Low, TicketPriority.Low)]
        [InlineData(TicketImpact.Medium, TicketUrgency.Medium, TicketPriority.Medium)]
        [InlineData(TicketImpact.Medium, TicketUrgency.High, TicketPriority.High)]
        [InlineData(TicketImpact.High, TicketUrgency.Low, TicketPriority.Medium)]
        [InlineData(TicketImpact.High, TicketUrgency.Medium, TicketPriority.High)]
        [InlineData(TicketImpact.High, TicketUrgency.High, TicketPriority.Critical)]
        public void Calculate_ReturnsPriorityForImpactAndUrgency(
            TicketImpact impact,
            TicketUrgency urgency,
            TicketPriority expectedPriority)
        {
            PriorityCalculationRules.Calculate(impact, urgency).Should().Be(expectedPriority);
        }
    }
}
