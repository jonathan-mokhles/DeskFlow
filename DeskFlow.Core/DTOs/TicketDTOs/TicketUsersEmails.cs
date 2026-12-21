using System;
using System.Collections.Generic;
using System.Text;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public class TicketUsersEmails
    {
        public string ReporterEmail { get; set; } = string.Empty;
        public string TechnicianEmail { get; set; } = string.Empty;
        public IReadOnlyCollection<string> SupportGroupLeaderEmails { get; set; } = Array.Empty<string>();
    }
}
