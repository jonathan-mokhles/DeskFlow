using DeskFlow.Core.DTOs.SupportGroupDTOs;
using DeskFlow.Core.ServicesContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "AdminOnly")]
    public class SupportGroupController : ControllerBase
    {
        private readonly ISupportGroupService _supportGroupService;

        public SupportGroupController(ISupportGroupService supportGroupService)
        {
            _supportGroupService = supportGroupService;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyCollection<SupportGroupResponseDTO>>> GetAll()
        {
            return Ok(await _supportGroupService.GetAllAsync());
        }

        [HttpGet("{supportGroupId:int}/members")]
        public async Task<ActionResult<IReadOnlyCollection<SupportGroupMemberResponseDTO>>> GetMembers(int supportGroupId)
        {
            return Ok(await _supportGroupService.GetMembersAsync(supportGroupId));
        }

        [HttpPut("{supportGroupId:int}/members/{userId}")]
        public async Task<IActionResult> SetMember(int supportGroupId, string userId, SetSupportGroupMemberDTO request)
        {
            await _supportGroupService.SetMemberAsync(supportGroupId, userId, request);
            return NoContent();
        }

        [HttpDelete("{supportGroupId:int}/members/{userId}")]
        public async Task<IActionResult> RemoveMember(int supportGroupId, string userId)
        {
            await _supportGroupService.RemoveMemberAsync(supportGroupId, userId);
            return NoContent();
        }
    }
}
