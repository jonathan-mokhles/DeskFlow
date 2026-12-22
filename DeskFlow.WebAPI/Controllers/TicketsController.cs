using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.shared;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.Core.Mappings;
using DeskFlow.Core.ServicesContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace DeskFlow.WebAPI.Controllers
{
    /// <summary>
    /// Controller for managing support tickets, providing endpoints for creating, retrieving, updating, and deleting tickets, as well as managing ticket status, priority, and assignment. Access to these endpoints is restricted based on user roles and authorization policies.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TicketsController : ControllerBase
    {
        ITicketService _ticketService;
        IAuthorizationService _authorizationService;
        /// <summary>
        /// Initializes a new instance of the TicketsController class with the specified ticket and authorization
        /// services.
        /// </summary>
        /// <param name="ticketService">The service used to manage and retrieve ticket data.</param>
        /// <param name="authorizationService">The service used to perform authorization checks for ticket-related operations.</param>
        public TicketsController(ITicketService ticketService, IAuthorizationService authorizationService )
        {
            _ticketService = ticketService;
            _authorizationService = authorizationService;
        }

        /// <summary>
        /// open new ticket.
        /// </summary>
        /// <param name="createTicketDTO"></param>
        /// <returns></returns>
        [HttpPost("")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> CreateTicket([FromBody] CreateTicketDTO createTicketDTO)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            Ticket createdTicket = await _ticketService.CreateTicketAsync(createTicketDTO);
            var responseDTO = createdTicket.ToFullResponseDto();
            return CreatedAtAction(nameof(GetTicketById), new { id = createdTicket.Id }, responseDTO);
        }

        /// <summary>
        /// Retrive ticket by Id.
        /// </summary>
        /// <remarks>Only the reporter, assigned agent, or admin can access the ticket details.</remarks>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(TicketResponseDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<TicketResponseDTO>> GetTicketById(int id)
        {
            var authorizationResult = await _authorizationService.AuthorizeAsync(User, id, "TicketParticipantOrAdmin");
            if(!authorizationResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden,new ApiErrorResponse
                {
                    Message = "You do not have permission to view this ticket.",
                    Errors = new List<string> { "Unauthorized access." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            var ticket = await _ticketService.GetTicketByIdAsync(id);
            return Ok(ticket);
        }

        /// <summary>
        /// Retrieves tickets with pagination and optional filtering by status, impact, urgency, priority, department, category, reporter, or assigned agent.
        /// </summary>
        /// <param name="queryParams">The query parameters for filtering and pagination.</param>
        /// <returns>A list of tickets matching the specified criteria.</returns>
        [HttpGet("")]
        [ProducesResponseType(typeof(IEnumerable<TicketResponseDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<TicketResponseDTO>>> GetAllTickets([FromQuery] TicketQueryParams queryParams)
        {
            var tickets = await _ticketService.GetAllTicketsAsync(queryParams);
            return Ok(tickets);
        }

        /// <summary>
        /// Updates ticket details other than status and assigned agent. Priority is calculated from impact and urgency.
        /// </summary>
        /// <remarks>Only the reporter or admin can update the ticket details.</remarks>
        /// <param name="id">The unique identifier of the ticket to update. Cannot be null or empty.</param>
        /// <param name="updateTicketDTO">An object containing the updated ticket details. All fields are required.</param>
        /// <returns>A 204 No Content response if the ticket is updated successfully; otherwise, a 400 Bad Request response containing error details.</returns>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> UpdateTicket(int id, UpdateTicketDTO updateTicketDTO)
        {
            if(id != updateTicketDTO.Id)
            {
                return BadRequest(new ApiErrorResponse
                {
                    Message = "Ticket ID is wrong.",
                    Errors = new List<string> { "ID mismatch." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }
            var authorizationResult = await _authorizationService.AuthorizeAsync(User, id, "ReporterOnly");
            if (!authorizationResult.Succeeded)
            {
                return Forbid();
            }
            await _ticketService.UpdateTicketAsync(updateTicketDTO.ToEntity());
            return NoContent();
        }


        /// <summary>
        /// Updates the status of the specified ticket to a new value.
        /// </summary>
        /// <remarks>This operation requires the caller to have appropriate permissions to modify the
        /// ticket. </remarks>
        /// <param name="ticketId">The unique identifier of the ticket to update.</param>
        /// <param name="statusDTO">An object containing the new status value and an optional comment.</param>
        /// <returns>A result indicating the outcome of the operation. Returns 204 No Content if the update is successful, or 400
        /// Bad Request if the new status value is invalid.</returns>
        [HttpPatch("{ticketId}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult> UpdateTicketStatus(int ticketId, TicketUpdateStatusDTO statusDTO)
        {
            if (!Enum.IsDefined(typeof(TicketStatus), statusDTO.NewStatus))
            {
                return BadRequest(new ApiErrorResponse
                {
                    Message = $"Invalid status value: {statusDTO.NewStatus}.",
                    Errors = new List<string> { "Status value is not defined." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }
            var result = await _authorizationService.AuthorizeAsync(User, ticketId, "TicketParticipantOrAdmin");
            if (!result.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
                {
                    Message = "You do not have permission to view this ticket's history.",
                    Errors = new List<string> { "Unauthorized access." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            await _ticketService.UpdateTicketStatus(ticketId, statusDTO);
            return NoContent();
        }


        /// <summary>
        /// Assigns an agent to the specified support ticket.
        /// </summary>
        /// <remarks>This action requires the caller to be an Admin or an Agent in the ticket's department.</remarks>
        /// <param name="ticketId">The unique identifier of the support ticket to which the agent will be assigned.</param>
        /// <param name="newTechnicianId">The unique identifier of the agent to assign to the ticket. Cannot be null or empty.</param>
        /// <returns>A result indicating the outcome of the operation. Returns a 204 No Content response if the assignment is
        /// successful.</returns>
        [HttpPatch("{ticketId}/assign")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]

        public async Task<ActionResult> AssignTechnician(int ticketId, string newTechnicianId)
        {
            var authorizationResult = await _authorizationService.AuthorizeAsync(User, ticketId, "AdminOrAgent");
            if(!authorizationResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
                {
                    Message = "You do not have permission to assign an agent to this ticket.",
                    Errors = new List<string> { "Unauthorized access." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }
            await _ticketService.AssignTechnician(ticketId, newTechnicianId);
            return NoContent();
        }

        /// <summary>
        /// Reassigns a ticket to another support group and clears its individual agent assignment.
        /// </summary>
        [HttpPatch("{ticketId}/reassign-support-group")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult> ReassignSupportGroup(int ticketId, ReassignTicketSupportGroupDTO reassignDTO)
        {
            var authorizationResult = await _authorizationService.AuthorizeAsync(User, ticketId, "AdminOrAgent");
            if (!authorizationResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
                {
                    Message = "You do not have permission to reassign this ticket.",
                    Errors = new List<string> { "Unauthorized access." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            await _ticketService.ReassignSupportGroupAsync(ticketId, reassignDTO);
            return NoContent();
        }


        /// <summary>
        /// Updates the impact and urgency of a ticket; priority is recalculated from those values.
        /// </summary>
        [HttpPatch("{ticketId}/impact-urgency")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult> UpdateTicketImpactUrgency(int ticketId, TicketImpactUrgencyUpdateDTO updateDTO)
        {
            var authorizationResult = await _authorizationService.AuthorizeAsync(User, ticketId, "AdminOrAgent");
            if (!authorizationResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
                {
                    Message = "You do not have permission to change this ticket's impact or urgency.",
                    Errors = new List<string> { "Unauthorized access." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            await _ticketService.UpdateTicketImpactUrgencyAsync(ticketId, updateDTO);
            return NoContent();
        }

        /// <summary>
        /// delete ticket of specidied Id
        /// </summary>
        /// <remarks>Admin only can delete tickets.</remarks>
        /// <param name="id">The unique identifier of the ticket to delete.</param>
        /// <returns>A result indicating the outcome of the operation. Returns 204 No Content if the deletion is successful, or 400 Bad Request if the ticket cannot be deleted.</returns>
        [HttpDelete("{id}")]
        [Authorize(policy: "AdminOnly")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> DeleteTicket(int id)
        {
            await _ticketService.DeleteTicket(id);
            return NoContent();
        }

        /// <summary>
        /// Retrieves the audit history for a specified ticket.
        /// </summary>
        /// <remarks>Returns a 404 response if the ticket does not exist, or a 401 response if the caller
        /// does not have permission to view the ticket's history.</remarks>
        /// <param name="ticketId">The unique identifier of the ticket for which to retrieve the audit history. Must be a valid ticket ID.</param>
        /// <returns>An <see cref="ActionResult{T}"/> containing a collection of <see cref="TicketAuditHistoryDTO"/> objects
        /// representing the ticket's audit history if found and authorized; otherwise, an error response indicating the
        /// reason for failure.</returns>
        [HttpGet("{ticketId}/history")]
        [ProducesResponseType(typeof(IEnumerable<TicketAuditHistoryDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest )]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden )]
        public async Task<ActionResult<IEnumerable<TicketAuditHistoryDTO>>> GetTicketHistory(int ticketId)
        {
            var result = await _authorizationService.AuthorizeAsync(User, ticketId, "TicketParticipantOrAdmin");
            if(!result.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse
                {
                    Message = "You do not have permission to view this ticket's history.",
                    Errors = new List<string> { "Unauthorized access." },
                    TraceId = HttpContext.TraceIdentifier
                });
            }
            var history = await _ticketService.GetTicketHistoryAsync(ticketId);
            return Ok(history);
        }


        
    }
}
