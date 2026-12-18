using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.Models.Entities;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize(Roles = Roller.Uye)]
public class MemberController : Controller
{
    private readonly IHayvanService _petService;
    private readonly IAsiService _vaccineService;
    private readonly IRandevuService _appointmentService;
    private readonly IKullaniciBilgiService _userContextResolver;
    private readonly UserManager<ApplicationUser> _userManager;

    public MemberController(
        IHayvanService petService,
        IAsiService vaccineService,
        IRandevuService appointmentService,
        IKullaniciBilgiService userContextResolver,
        UserManager<ApplicationUser> userManager)
    {
        _petService = petService;
        _vaccineService = vaccineService;
        _appointmentService = appointmentService;
        _userContextResolver = userContextResolver;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var appUser = await _userManager.GetUserAsync(User);
        var pets = await _petService.GetAccessiblePetsAsync(user);
        var appointments = await _appointmentService.GetAccessibleAppointmentsAsync(user);
        var vaccines = await _vaccineService.GetAccessibleVaccinesAsync(user);

        var model = new MemberDashboardViewModel
        {
            FullName = appUser?.FullName ?? User.Identity?.Name ?? "Üye",
            PetCount = pets.Count,
            ActiveAppointmentCount = appointments.Count(a => a.Status is AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi),
            UpcomingVaccineCount = vaccines.Count(v => v.DueStatus is "Yaklaşıyor" or "Gecikmiş")
        };

        return View(model);
    }

    public async Task<IActionResult> VaccineCalendar()
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var vaccines = await _vaccineService.GetAccessibleVaccinesAsync(user);
        return View(vaccines);
    }
}
