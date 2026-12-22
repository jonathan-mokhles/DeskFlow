using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.AuditDTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "AdminOnly")]
    public class AuditController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public AuditController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyCollection<SystemAuditLogResponseDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyCollection<SystemAuditLogResponseDTO>>> Get(
            [FromQuery] string? entityType,
            [FromQuery] string? performedById,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 25)
        {
            var logs = await _unitOfWork.SystemAuditLog.GetAsync(
                entityType,
                performedById,
                from,
                to,
                pageNumber,
                pageSize);

            var response = logs.Select(log => new SystemAuditLogResponseDTO
            {
                Id = log.Id,
                EntityType = log.EntityType,
                EntityId = log.EntityId,
                Action = log.Action,
                OldValue = log.OldValue,
                NewValue = log.NewValue,
                PerformedById = log.PerformedById,
                PerformedByName = log.PerformedBy?.FullName ?? string.Empty,
                OccurredAt = log.OccurredAt,
                Reason = log.Reason
            }).ToArray();

            return Ok(response);
        }
    }
}
