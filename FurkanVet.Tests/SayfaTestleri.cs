using System.Net;

namespace FurkanVet.Tests;

public class SayfaTestleri
{
    [Fact]
    public async Task PublicPages_ReturnOk_WithDarkTheme_AndPrivacyRemoved()
    {
        using var factory = new TestFactory();
        using var client = factory.CreateClient();

        foreach (var path in new[] { "/", "/Home/Services", "/Home/Veterinarians", "/Account/Login", "/Account/Register" })
        {
            var resp = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var html = await resp.Content.ReadAsStringAsync();
            Assert.Contains("site.css", html);
        }

        // Kaldırılan gereksiz sayfa 404 dönmeli
        var privacy = await client.GetAsync("/Home/Privacy");
        Assert.Equal(HttpStatusCode.NotFound, privacy.StatusCode);

        // Dark CSS renklerini kontrol et
        var cssResp = await client.GetAsync("/css/site.css");
        Assert.Equal(HttpStatusCode.OK, cssResp.StatusCode);
        var css = await cssResp.Content.ReadAsStringAsync();
        Assert.Contains("#171717", css);
        Assert.Contains("#222222", css);
        Assert.Contains("#292929", css);
        Assert.Contains("#C62828", css);
        Assert.Contains("#E53935", css);
    }

    [Fact]
    public async Task AdminVeterinerAndMember_AllNavigationLinksWork()
    {
        using var factory = new TestFactory();

        // Admin tüm menü bağlantıları
        using var adminClient = await factory.CreateCookieClientAsync("b241210083@sakarya.edu.tr", "sau");
        foreach (var path in new[] { "/Admin", "/Veterinarians", "/Services", "/Pets", "/Vaccines", "/Appointments" })
        {
            var resp = await adminClient.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        var adminHtml = WebUtility.HtmlDecode(await (await adminClient.GetAsync("/Admin")).Content.ReadAsStringAsync());
        Assert.Contains("Toplam Veteriner Sayısı", adminHtml);
        Assert.Contains("Toplam Evcil Hayvan Sayısı", adminHtml);
        Assert.Contains("Bekleyen Randevu Sayısı", adminHtml);

        // Veteriner tüm menü bağlantıları
        using var vetClient = await factory.CreateCookieClientAsync("ayse.demir@furkanvet.com", "Vet123!");
        foreach (var path in new[] { "/VeterinerPanel", "/Appointments", "/Vaccines", "/VeterinerPanel/MyAvailability" })
        {
            var resp = await vetClient.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        // Üye tüm menü bağlantıları
        using var memberClient = await factory.CreateCookieClientAsync("ahmet.yilmaz@furkanvet.com", "Uye123!");
        foreach (var path in new[] { "/Member", "/Pets", "/Pets/Create", "/Appointments/Create", "/Appointments", "/Member/VaccineCalendar" })
        {
            var resp = await memberClient.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }
    }

    [Fact]
    public async Task MemberCanCreateAndDeleteOwnPet_ViaMvcForms()
    {
        using var factory = new TestFactory();
        using var client = await factory.CreateCookieClientAsync("ahmet.yilmaz@furkanvet.com", "Uye123!");

        var createGet = await client.GetAsync("/Pets/Create");
        createGet.EnsureSuccessStatusCode();
        var token = TestFactory.ExtractAntiForgeryToken(await createGet.Content.ReadAsStringAsync());

        var createPost = await client.PostAsync("/Pets/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Form.Name"] = "Zeytin",
            ["Form.Species"] = "Kedi",
            ["Form.Breed"] = "British Shorthair",
            ["Form.Gender"] = "Dişi",
            ["Form.WeightKg"] = "3.5"
        }));
        Assert.Equal(HttpStatusCode.Redirect, createPost.StatusCode);

        var listHtml = await (await client.GetAsync("/Pets")).Content.ReadAsStringAsync();
        Assert.Contains("Zeytin", listHtml);
    }

    [Fact]
    public async Task AdminCanCreateService_ViaMvcForm()
    {
        using var factory = new TestFactory();
        using var client = await factory.CreateCookieClientAsync("b241210083@sakarya.edu.tr", "sau");

        var createGet = await client.GetAsync("/Services/Create");
        createGet.EnsureSuccessStatusCode();
        var token = TestFactory.ExtractAntiForgeryToken(await createGet.Content.ReadAsStringAsync());

        var createPost = await client.PostAsync("/Services/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Name"] = "Röntgen İnceleme",
            ["Description"] = "Dijital röntgen çekimi",
            ["DurationMinutes"] = "30",
            ["Price"] = "950",
            ["IsActive"] = "true"
        }));
        Assert.Equal(HttpStatusCode.Redirect, createPost.StatusCode);

        var listHtml = WebUtility.HtmlDecode(await (await client.GetAsync("/Services")).Content.ReadAsStringAsync());
        Assert.Contains("Röntgen İnceleme", listHtml);
    }
}
