using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using FurkanVet.Models;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Controllers;

public class HomeController : Controller
{
    private readonly IHizmetService _serviceCatalog;
    private readonly IVeterinerService _veterinaryService;

    public HomeController(IHizmetService serviceCatalog, IVeterinerService veterinaryService)
    {
        _serviceCatalog = serviceCatalog;
        _veterinaryService = veterinaryService;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> Services()
    {
        var services = await _serviceCatalog.GetAllAsync(onlyActive: true);
        return View(services);
    }

    public async Task<IActionResult> Veterinarians()
    {
        var vets = await _veterinaryService.GetAllAsync(onlyActive: true);
        return View(vets);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
