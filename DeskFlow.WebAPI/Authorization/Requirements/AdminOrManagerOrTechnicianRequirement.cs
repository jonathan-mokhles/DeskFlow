using Microsoft.AspNetCore.Authorization;

namespace DeskFlow.Core.Authorization.Requirements
{
    public class AdminOrManagerOrTechnicianRequirement : IAuthorizationRequirement
    {
        public AdminOrManagerOrTechnicianRequirement() { }
    }
}
