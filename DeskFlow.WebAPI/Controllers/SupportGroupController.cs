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

        [HttpGet("{supportGroupId:int}")]
        public async Task<ActionResult<SupportGroupResponseDTO>> GetById(int supportGroupId)
        {
            return Ok(await _supportGroupService.GetByIdAsync(supportGroupId));
        }

        [HttpPost]
        public async Task<ActionResult<SupportGroupResponseDTO>> Create(CreateSupportGroupDTO request)
        {
            int id = await _supportGroupService.CreateAsync(request);
            var created = await _supportGroupService.GetByIdAsync(id);
            return CreatedAtAction(nameof(GetById), new { supportGroupId = id }, created);
        }

        [HttpPut("{supportGroupId:int}")]
        public async Task<IActionResult> Update(int supportGroupId, UpdateSupportGroupDTO request)
        {
            await _supportGroupService.UpdateAsync(supportGroupId, request);
            return NoContent();
        }

        [HttpDelete("{supportGroupId:int}")]
        public async Task<IActionResult> Delete(int supportGroupId)
        {
            await _supportGroupService.DeleteAsync(supportGroupId);
            return NoContent();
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
