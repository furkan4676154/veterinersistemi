using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using FurkanVet.Models;
using FurkanVet.Data;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Services;

public class KullaniciBilgiService : IKullaniciBilgiService
{
    private readonly AppDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KullaniciBilgiService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<UserAccessContext> ResolveCurrentAsync() =>
        ResolveAsync(_httpContextAccessor.HttpContext?.User);

    public async Task<UserAccessContext> ResolveAsync(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return new UserAccessContext();
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.Identity.Name ?? string.Empty;
        var isAdmin = principal.IsInRole(Roller.Admin);
        var isVeteriner = principal.IsInRole(Roller.Veteriner);
        var isUye = principal.IsInRole(Roller.Uye);

        int? vetId = null;
        if (isVeteriner && !string.IsNullOrEmpty(userId))
        {
            vetId = await _context.Veterinarians
                .AsNoTracking()
                .Where(v => v.UserId == userId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();
        }

        return new UserAccessContext
        {
            UserId = userId,
            Email = email,
            IsAdmin = isAdmin,
            IsVeteriner = isVeteriner,
            IsUye = isUye,
            VeterinaryId = vetId
        };
    }
}
