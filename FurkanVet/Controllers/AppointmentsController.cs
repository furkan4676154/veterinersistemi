using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.DTOs;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;
using FurkanVet.ViewModels;

namespace FurkanVet.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IRandevuService _appointmentService;
    private readonly IHayvanService _petService;
    private readonly IHizmetService _serviceCatalog;
    private readonly IVeterinerService _veterinaryService;
    private readonly IKullaniciBilgiService _userContextResolver;

    public AppointmentsController(
        IRandevuService appointmentService,
        IHayvanService petService,
        IHizmetService serviceCatalog,
        IVeterinerService veterinaryService,
        IKullaniciBilgiService userContextResolver)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceCatalog = serviceCatalog;
        _veterinaryService = veterinaryService;
        _userContextResolver = userContextResolver;
    }

    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var items = await _appointmentService.GetAccessibleAppointmentsAsync(user, status);
        ViewBag.SelectedStatus = status;
        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.GetByIdAsync(id, user);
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
        var model = new AppointmentFormViewModel
        {
            Form = new AppointmentCreateDto
            {
                AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
            },
            Pets = await _petService.GetAccessiblePetsAsync(user),
            Services = await _serviceCatalog.GetAllAsync(onlyActive: true),
            Veterinarians = await _veterinaryService.GetAllAsync(onlyActive: true)
        };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        model.Pets = await _petService.GetAccessiblePetsAsync(user);
        model.Services = await _serviceCatalog.GetAllAsync(onlyActive: true);
        model.Veterinarians = await _veterinaryService.GetAllAsync(onlyActive: true);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _appointmentService.CreateAsync(model.Form, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            return View(model);
        }

        TempData["Success"] = "Randevu talebiniz oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.GetByIdAsync(id, user);
        if (!result.Succeeded)
        {
            return NotFound();
        }

        var a = result.Data!;
        var model = new AppointmentEditViewModel
        {
            Id = a.Id,
            Pets = await _petService.GetAccessiblePetsAsync(user),
            Services = await _serviceCatalog.GetAllAsync(onlyActive: true),
            Veterinarians = await _veterinaryService.GetAllAsync(onlyActive: true),
            Form = new AppointmentUpdateDto
            {
                PetId = a.PetId,
                ServiceId = a.ServiceId,
                VeterinaryId = a.VeterinaryId,
                AppointmentDate = a.AppointmentDate,
                StartTime = a.StartTime,
                Status = a.Status,
                Notes = a.Notes
            }
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentEditViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        model.Id = id;
        model.Pets = await _petService.GetAccessiblePetsAsync(user);
        model.Services = await _serviceCatalog.GetAllAsync(onlyActive: true);
        model.Veterinarians = await _veterinaryService.GetAllAsync(onlyActive: true);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _appointmentService.UpdateAsync(id, model.Form, user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = "Randevu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.DeleteAsync(id, user);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Randevu silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.ApproveAsync(id, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Randevu onaylandı.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.RejectAsync(id, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Randevu reddedildi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.CancelAsync(id, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Randevu iptal edildi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Complete(int id)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var result = await _appointmentService.GetByIdAsync(id, user);
        if (!result.Succeeded)
        {
            return result.StatusCode == 403 ? Forbid() : NotFound();
        }

        var appointment = result.Data!;
        var model = new CompleteAppointmentViewModel
        {
            Appointment = appointment,
            Note = appointment.ExaminationNote is null
                ? new ExaminationNoteCreateDto()
                : new ExaminationNoteCreateDto
                {
                    Diagnosis = appointment.ExaminationNote.Diagnosis,
                    Treatment = appointment.ExaminationNote.Treatment,
                    Prescription = appointment.ExaminationNote.Prescription,
                    Notes = appointment.ExaminationNote.Notes
                }
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CompleteAppointmentViewModel model)
    {
        var user = await _userContextResolver.ResolveAsync(User);
        var apptResult = await _appointmentService.GetByIdAsync(id, user);
        if (!apptResult.Succeeded)
        {
            return apptResult.StatusCode == 403 ? Forbid() : NotFound();
        }

        model.Appointment = apptResult.Data!;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _appointmentService.CompleteWithNoteAsync(id, model.Note, user);
        if (!result.Succeeded)
        {
            if (result.StatusCode == 403)
                return Forbid();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Muayene notu kaydedilemedi.");
            return View(model);
        }

        TempData["Success"] = "Randevu tamamlandı ve muayene notu kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
