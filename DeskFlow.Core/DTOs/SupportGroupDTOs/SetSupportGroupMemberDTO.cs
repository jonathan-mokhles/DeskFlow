using DeskFlow.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Core.DTOs.SupportGroupDTOs
{
    public class SetSupportGroupMemberDTO
    {
        [EnumDataType(typeof(SupportGroupResponsibility))]
        public SupportGroupResponsibility Responsibility { get; set; }
    }
}
