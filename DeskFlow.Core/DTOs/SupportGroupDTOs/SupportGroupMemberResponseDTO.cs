using DeskFlow.Core.Enums;

namespace DeskFlow.Core.DTOs.SupportGroupDTOs
{
    public class SupportGroupMemberResponseDTO
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public SupportGroupResponsibility Responsibility { get; set; }
    }
}
