using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FurkanVet.Models;
using FurkanVet.Data;
using FurkanVet.Models.Enums;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            TotalVeterinarians = await _context.Veterinarians.CountAsync(),
            TotalPets = await _context.Pets.CountAsync(),
            PendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor)
        };

        return View(model);
    }
}
