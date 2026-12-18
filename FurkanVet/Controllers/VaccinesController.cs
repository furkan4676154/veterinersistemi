using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
public class VaccinesController : Controller
{
    private readonly IAsiService _vaccineService;
    private readonly IHayvanService _petService;
    private readonly IVeterinerService _veterinaryService;
    private readonly IKullaniciBilgiService _userContextResolver;

    public VaccinesController(
        IAsiService vaccineService,
        IHayvanService petService,
        IVeterinerService veterinaryService,
        IKullaniciBilgiService userContextResolver)
    {
        _vaccineService = vaccineService;
        _petService = petService;
        _veterinaryService = veterinaryService;
        _userContextResolver = userContextResolver;
    }

    public async Task<IActionResult> Index(int? petId = null)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var vaccines = await _vaccineService.GetAccessibleVaccinesAsync(user, petId);
        return View(vaccines);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var model = new VaccineFormViewModel
        {
            IsAdmin = user.IsAdmin,
            Pets = await _petService.GetAccessiblePetsAsync(user),
            Veterinarians = user.IsAdmin ? await _veterinaryService.GetAllAsync() : [],
            Form = new VaccineUpsertDto
            {
                PetId = petId ?? 0,
                AppliedDate = DateOnly.FromDateTime(DateTime.Today),
                VeterinaryId = user.VeterinaryId
            }
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccineFormViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        model.IsAdmin = user.IsAdmin;
        model.Pets = await _petService.GetAccessiblePetsAsync(user);
        model.Veterinarians = user.IsAdmin ? await _veterinaryService.GetAllAsync() : [];

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _vaccineService.CreateAsync(model.Form, user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _vaccineService.GetByIdAsync(id, user);
        if (!result.Succeeded)
        {
            return result.StatusCode == 403 ? Forbid() : NotFound();
        }

        var v = result.Data!;
        var model = new VaccineFormViewModel
        {
            Id = v.Id,
            IsAdmin = user.IsAdmin,
            Pets = await _petService.GetAccessiblePetsAsync(user),
            Veterinarians = user.IsAdmin ? await _veterinaryService.GetAllAsync() : [],
            Form = new VaccineUpsertDto
            {
                PetId = v.PetId,
                VeterinaryId = v.VeterinaryId,
                VaccineName = v.VaccineName,
                AppliedDate = v.AppliedDate,
                NextDueDate = v.NextDueDate,
                Notes = v.Notes
            }
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccineFormViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        model.Id = id;
        model.IsAdmin = user.IsAdmin;
        model.Pets = await _petService.GetAccessiblePetsAsync(user);
        model.Veterinarians = user.IsAdmin ? await _veterinaryService.GetAllAsync() : [];

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _vaccineService.UpdateAsync(id, model.Form, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();
            if (result.StatusCode == 404)
                return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _vaccineService.DeleteAsync(id, user);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Aşı kaydı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
