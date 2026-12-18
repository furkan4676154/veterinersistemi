using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.DTOs;
using FurkanVet.Models.Entities;
using FurkanVet.Services.Interfaces;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly IHayvanService _petService;
    private readonly IKullaniciBilgiService _userContextResolver;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(
        IHayvanService petService,
        IKullaniciBilgiService userContextResolver,
        UserManager<ApplicationUser> userManager)
    {
        _petService = petService;
        _userContextResolver = userContextResolver;
        _userManager = userManager;
    }

    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    public async Task<IActionResult> Index()
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var pets = await _petService.GetAccessiblePetsAsync(user);
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _petService.GetDetailsAsync(id, user);
        if (!result.Succeeded)
        {
            return result.StatusCode == 403 ? Forbid() : NotFound();
        }

        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    public async Task<IActionResult> Create()
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var model = new PetFormViewModel
        {
            Form = new PetUpsertDto(),
            IsAdmin = user.IsAdmin,
            Owners = user.IsAdmin ? await GetMemberOptionsAsync() : []
        };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        model.IsAdmin = user.IsAdmin;
        model.Owners = user.IsAdmin ? await GetMemberOptionsAsync() : [];

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _petService.CreateAsync(model.Form, user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan eklenemedi.");
            return View(model);
        }

        TempData["Success"] = "Evcil hayvan kaydı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _petService.GetByIdAsync(id, user);
        if (!result.Succeeded)
        {
            return result.StatusCode == 403 ? Forbid() : NotFound();
        }

        var pet = result.Data!;
        var model = new PetFormViewModel
        {
            Id = pet.Id,
            IsAdmin = user.IsAdmin,
            Owners = user.IsAdmin ? await GetMemberOptionsAsync() : [],
            Form = new PetUpsertDto
            {
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                Gender = pet.Gender,
                BirthDate = pet.BirthDate,
                WeightKg = pet.WeightKg,
                Notes = pet.Notes,
                OwnerId = pet.OwnerId
            }
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        model.Id = id;
        model.IsAdmin = user.IsAdmin;
        model.Owners = user.IsAdmin ? await GetMemberOptionsAsync() : [];

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _petService.UpdateAsync(id, model.Form, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();
            if (result.StatusCode == 404)
                return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız.");
            return View(model);
        }

        TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _petService.DeleteAsync(id, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();

            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Evcil hayvan kaydı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<OwnerOptionViewModel>> GetMemberOptionsAsync()
    {
        var members = await _userManager.GetUsersInRoleAsync(Roller.Uye);
        return members
            .OrderBy(u => u.FullName)
            .Select(u => new OwnerOptionViewModel
            {
                Id = u.Id,
                DisplayName = $"{u.FullName} ({u.Email})"
            })
            .ToList();
    }
}
