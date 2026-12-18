using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Controllers;

[Authorize(Roles = Roller.Admin)]
public class ServicesController : Controller
{
    private readonly IHizmetService _serviceCatalog;

    public ServicesController(IHizmetService serviceCatalog)
    {
        _serviceCatalog = serviceCatalog;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _serviceCatalog.GetAllAsync();
        return View(items);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ServiceUpsertDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceUpsertDto model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _serviceCatalog.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet eklenemedi.");
            return View(model);
        }

        TempData["Success"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _serviceCatalog.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        ViewBag.ServiceId = id;
        return View(new ServiceUpsertDto
        {
            Name = item.Name,
            Description = item.Description,
            DurationMinutes = item.DurationMinutes,
            Price = item.Price,
            IsActive = item.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceUpsertDto model)
    {
        ViewBag.ServiceId = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _serviceCatalog.UpdateAsync(id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = "Hizmet bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceCatalog.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Hizmet silindi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
