using Microsoft.AspNetCore.Mvc;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Api;

[ApiController]
[Route("api/services")]
public class HizmetApiController : ControllerBase
{
    private readonly IHizmetService _serviceCatalog;

    public HizmetApiController(IHizmetService serviceCatalog)
    {
        _serviceCatalog = serviceCatalog;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ServiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var services = await _serviceCatalog.GetAllAsync(onlyActive: true);
        return Ok(services);
    }
}
