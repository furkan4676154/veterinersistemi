using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.DTOs;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPanelController : Controller
{
    private readonly IRandevuService _appointmentService;
    private readonly IVeterinerService _veterinaryService;
    private readonly IKullaniciBilgiService _userContextResolver;

    public VeterinerPanelController(
        IRandevuService appointmentService,
        IVeterinerService veterinaryService,
        IKullaniciBilgiService userContextResolver)
    {
        _appointmentService = appointmentService;
        _veterinaryService = veterinaryService;
        _userContextResolver = userContextResolver;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var appointments = await _appointmentService.GetAccessibleAppointmentsAsync(user);
        var vet = user.VeterinaryId.HasValue
            ? await _veterinaryService.GetByIdAsync(user.VeterinaryId.Value)
            : null;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var model = new VeterinerDashboardViewModel
        {
            VeterinaryName = vet?.FullName ?? User.Identity?.Name ?? "Veteriner",
            PendingCount = appointments.Count(a => a.Status == AppointmentStatus.Bekliyor),
            ApprovedCount = appointments.Count(a => a.Status == AppointmentStatus.Onaylandi),
            UpcomingAppointments = appointments
                .Where(a => a.AppointmentDate >= today &&
                            a.Status is AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Take(5)
                .ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> MyAvailability()
    {
        var user = await _userContextResolver.ResolveAsync(User);
        if (!user.VeterinaryId.HasValue)
        {
            TempData["Error"] = "Hesabınıza bağlı bir veteriner profili bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var vet = await _veterinaryService.GetByIdAsync(user.VeterinaryId.Value);
        if (vet is null)
        {
            return NotFound();
        }

        var model = new AvailabilityManagementViewModel
        {
            Veterinary = vet,
            Availabilities = await _veterinaryService.GetAvailabilitiesAsync(vet.Id),
            NewAvailability = new AvailabilityCreateDto()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(AvailabilityCreateDto newAvailability)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        if (!user.VeterinaryId.HasValue)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Lütfen geçerli bir gün ve saat aralığı giriniz.";
            return RedirectToAction(nameof(MyAvailability));
        }

        var result = await _veterinaryService.AddAvailabilityAsync(user.VeterinaryId.Value, newAvailability, user);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Müsaitlik saati eklendi.";
        }

        return RedirectToAction(nameof(MyAvailability));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _veterinaryService.DeleteAvailabilityAsync(id, user);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Müsaitlik saati silindi.";
        }

        return RedirectToAction(nameof(MyAvailability));
    }
}
