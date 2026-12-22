using DeskFlow.Core.DTOs.ServiceCatalogDTOs;
using DeskFlow.Core.ServicesContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DeskFlow.WebAPI.Controllers
{
    [Route("api/service-catalog")]
    [ApiController]
    [Authorize]
    public class ServiceCatalogController : ControllerBase
    {
        private readonly IServiceCatalogService _serviceCatalogService;

        public ServiceCatalogController(IServiceCatalogService serviceCatalogService)
        {
            _serviceCatalogService = serviceCatalogService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ServiceCatalogItemResponseDTO>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<ServiceCatalogItemResponseDTO>>> GetAll()
        {
            var includeInactive = User.IsInRole("Admin");
            return Ok(await _serviceCatalogService.GetAllAsync(includeInactive));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ServiceCatalogItemResponseDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ServiceCatalogItemResponseDTO>> GetById(int id)
        {
            var includeInactive = User.IsInRole("Admin");
            return Ok(await _serviceCatalogService.GetByIdAsync(id, includeInactive));
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(ServiceCatalogItemResponseDTO), StatusCodes.Status201Created)]
        public async Task<ActionResult<ServiceCatalogItemResponseDTO>> Create(ServiceCatalogItemCreateDTO request)
        {
            var created = await _serviceCatalogService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Update(int id, ServiceCatalogItemCreateDTO request)
        {
            await _serviceCatalogService.UpdateAsync(id, request);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Deactivate(int id)
        {
            await _serviceCatalogService.DeactivateAsync(id);
            return NoContent();
        }
    }
}
