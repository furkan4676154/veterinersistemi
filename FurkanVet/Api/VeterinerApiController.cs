using Microsoft.AspNetCore.Mvc;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinerApiController : ControllerBase
{
    private readonly IVeterinerService _veterinaryService;

    public VeterinerApiController(IVeterinerService veterinaryService)
    {
        _veterinaryService = veterinaryService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<VeterinaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] int? serviceId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _veterinaryService.GetPagedAsync(search, serviceId, onlyActive: true, page, pageSize);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var vet = await _veterinaryService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound(new { message = "Veteriner bulunamadı." });
        }

        return Ok(vet);
    }
}
