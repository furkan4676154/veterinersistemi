using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Api;

[ApiController]
[Route("api/pets")]
[Authorize(Policy = "ApiOrCookieAuth")]
public class HayvanApiController : ControllerBase
{
    private readonly IAsiService _vaccineService;
    private readonly IKullaniciBilgiService _userContextResolver;

    public HayvanApiController(IAsiService vaccineService, IKullaniciBilgiService userContextResolver)
    {
        _vaccineService = vaccineService;
        _userContextResolver = userContextResolver;
    }

    [HttpGet("{id:int}/vaccines")]
    [ProducesResponseType(typeof(PetVaccineScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVaccines(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _vaccineService.GetPetVaccineScheduleAsync(id, user);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }
}
