using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinariansController : Controller
{
    private readonly IVeterinerService _veterinaryService;
    private readonly IHizmetService _serviceCatalog;
    private readonly IKullaniciBilgiService _userContextResolver;

    public VeterinariansController(
        IVeterinerService veterinaryService,
        IHizmetService serviceCatalog,
        IKullaniciBilgiService userContextResolver)
    {
        _veterinaryService = veterinaryService;
        _serviceCatalog = serviceCatalog;
        _userContextResolver = userContextResolver;
    }

    public async Task<IActionResult> Index()
    {
        var vets = await _veterinaryService.GetAllAsync();
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinaryFormViewModel
        {
            Form = new VeterinaryUpsertDto(),
            AllServices = await _serviceCatalog.GetAllAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinaryFormViewModel model)
    {
        model.AllServices = await _serviceCatalog.GetAllAsync();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _veterinaryService.CreateAsync(model.Form);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner eklenemedi.");
            return View(model);
        }

        TempData["Success"] = "Veteriner başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _veterinaryService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var model = new VeterinaryFormViewModel
        {
            Id = vet.Id,
            Form = new VeterinaryUpsertDto
            {
                FullName = vet.FullName,
                Specialty = vet.Specialty,
                Email = vet.Email,
                Phone = vet.Phone,
                IsActive = vet.IsActive,
                SelectedServiceIds = vet.ServiceIds
            },
            AllServices = await _serviceCatalog.GetAllAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinaryFormViewModel model)
    {
        model.Id = id;
        model.AllServices = await _serviceCatalog.GetAllAsync();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _veterinaryService.UpdateAsync(id, model.Form);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _veterinaryService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Veteriner silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Availability(int id)
    {
        var vet = await _veterinaryService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var model = new AvailabilityManagementViewModel
        {
            Veterinary = vet,
            Availabilities = await _veterinaryService.GetAvailabilitiesAsync(id),
            NewAvailability = new AvailabilityCreateDto()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int veterinaryId, AvailabilityCreateDto newAvailability)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Geçerli bir gün ve saat aralığı giriniz.";
            return RedirectToAction(nameof(Availability), new { id = veterinaryId });
        }

        var result = await _veterinaryService.AddAvailabilityAsync(veterinaryId, newAvailability, user);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Müsaitlik saati eklendi.";
        }

        return RedirectToAction(nameof(Availability), new { id = veterinaryId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int veterinaryId)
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

        return RedirectToAction(nameof(Availability), new { id = veterinaryId });
    }
}
