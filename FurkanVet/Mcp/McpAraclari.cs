using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using FurkanVet.DTOs;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Mcp;

[McpServerToolType]
public class McpAraclari
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    private readonly IRandevuService _appointmentService;
    private readonly IHayvanService _petService;
    private readonly IAsiService _vaccineService;
    private readonly IKullaniciBilgiService _userContextResolver;

    public McpAraclari(
        IRandevuService appointmentService,
        IHayvanService petService,
        IAsiService vaccineService,
        IKullaniciBilgiService userContextResolver)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _vaccineService = vaccineService;
        _userContextResolver = userContextResolver;
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih (yyyy-MM-dd) için uygun veteriner hekimleri ve boş randevu saatlerini döndürür.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmet ID değeri")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd)")] string tarih)
    {
        var user = await _userContextResolver.ResolveCurrentAsync();
        if (!user.IsAuthenticated)
        {
            return Serialize(new { basarili = false, hata = "Yetkisiz erişim. Önce giriş yapmalısınız." });
        }

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return Serialize(new { basarili = false, hata = "Tarih formatı yyyy-MM-dd olmalıdır." });
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!result.Succeeded)
        {
            return Serialize(new { basarili = false, durumKodu = result.StatusCode, hata = result.ErrorMessage });
        }

        return Serialize(new { basarili = true, veri = result.Data });
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Yetkili kullanıcının evcil hayvanının adına göre aşı geçmişini, yaklaşan ve gecikmiş dozlarını döndürür.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Evcil hayvanın adı")] string hayvanAdi)
    {
        var user = await _userContextResolver.ResolveCurrentAsync();
        if (!user.IsAuthenticated)
        {
            return Serialize(new { basarili = false, hata = "Yetkisiz erişim." });
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return Serialize(new { basarili = false, hata = "Hayvan adı boş olamaz." });
        }

        var matches = await _petService.FindAccessiblePetsByNameAsync(hayvanAdi, user);
        if (matches.Count == 0)
        {
            return Serialize(new { basarili = false, hata = $"'{hayvanAdi}' isimli erişilebilir bir evcil hayvan bulunamadı." });
        }

        if (matches.Count > 1)
        {
            return Serialize(new
            {
                basarili = true,
                belirsizlik = true,
                mesaj = $"'{hayvanAdi}' isminde birden fazla evcil hayvan bulundu. Lütfen ilgili hayvanı seçiniz.",
                secenekler = matches.Select(p => new
                {
                    hayvanId = p.Id,
                    ad = p.Name,
                    tur = p.Species,
                    cins = p.Breed
                })
            });
        }

        var schedule = await _vaccineService.GetPetVaccineScheduleAsync(matches[0].Id, user);
        if (!schedule.Succeeded)
        {
            return Serialize(new { basarili = false, durumKodu = schedule.StatusCode, hata = schedule.ErrorMessage });
        }

        return Serialize(new { basarili = true, belirsizlik = false, veri = schedule.Data });
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Yetkili kullanıcı için müsaitlik ve çakışma kontrollerini yaparak veritabanında yeni randevu oluşturur.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Evcil hayvan ID")] int hayvanId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Veteriner ID")] int veterinerId,
        [Description("Randevu tarihi (yyyy-MM-dd)")] string tarih,
        [Description("Başlangıç saati (HH:mm)")] string saat,
        [Description("Opsiyonel randevu notu")] string? notlar = null)
    {
        var user = await _userContextResolver.ResolveCurrentAsync();
        if (!user.IsAuthenticated)
        {
            return Serialize(new { basarili = false, hata = "Yetkisiz erişim." });
        }

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return Serialize(new { basarili = false, hata = "Tarih formatı yyyy-MM-dd olmalıdır." });
        }

        if (!TimeSpan.TryParseExact(saat, @"hh\:mm", CultureInfo.InvariantCulture, out var parsedTime))
        {
            return Serialize(new { basarili = false, hata = "Saat formatı HH:mm olmalıdır." });
        }

        var dto = new AppointmentCreateDto
        {
            PetId = hayvanId,
            ServiceId = hizmetId,
            VeterinaryId = veterinerId,
            AppointmentDate = parsedDate,
            StartTime = parsedTime,
            Notes = notlar
        };

        var result = await _appointmentService.CreateAsync(dto, user);
        if (!result.Succeeded)
        {
            return Serialize(new { basarili = false, durumKodu = result.StatusCode, hata = result.ErrorMessage });
        }

        return Serialize(new
        {
            basarili = true,
            mesaj = "Randevu başarıyla oluşturuldu.",
            randevu = result.Data
        });
    }

    private static string Serialize(object payload) => JsonSerializer.Serialize(payload, JsonOptions);
}
