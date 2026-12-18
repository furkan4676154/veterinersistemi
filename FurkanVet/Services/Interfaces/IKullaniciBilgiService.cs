using System.Security.Claims;

namespace FurkanVet.Services.Interfaces;

public class UserAccessContext
{
    public string UserId { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool IsAdmin { get; init; }
    public bool IsVeteriner { get; init; }
    public bool IsUye { get; init; }
    public int? VeterinaryId { get; init; }

    public bool IsAuthenticated => !string.IsNullOrEmpty(UserId);
}

public interface IKullaniciBilgiService
{
    Task<UserAccessContext> ResolveAsync(ClaimsPrincipal? principal);
    Task<UserAccessContext> ResolveCurrentAsync();
}
