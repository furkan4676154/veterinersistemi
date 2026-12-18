using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.DTOs;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Api;

[ApiController]
[Route("api/appointments")]
public class RandevuApiController : ControllerBase
{
    private readonly IRandevuService _appointmentService;
    private readonly IKullaniciBilgiService _userContextResolver;

    public RandevuApiController(
        IRandevuService appointmentService,
        IKullaniciBilgiService userContextResolver)
    {
        _appointmentService = appointmentService;
        _userContextResolver = userContextResolver;
    }

    [HttpGet("available")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AvailableSlotsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailable([FromQuery] int serviceId, [FromQuery] string date)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var parsedDate))
        {
            return BadRequest(new { message = "Tarih formatı yyyy-MM-dd olmalıdır." });
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }

    [HttpGet]
    [Authorize(Policy = "ApiOrCookieAuth")]
    [ProducesResponseType(typeof(List<AppointmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll([FromQuery] AppointmentStatus? status = null, [FromQuery] DateOnly? date = null)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var items = await _appointmentService.GetAccessibleAppointmentsAsync(user, status, date);
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = "ApiOrCookieAuth")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] AppointmentCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.CreateAsync(dto, user);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetAll), new { id = result.Data!.Id }, result.Data);
    }
}
