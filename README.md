# FurkanVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

B241210083

Eyyüp Furkan Aytar

2. Öğretim A Grubu

https://github.com/furkan4676154/veterinersistemi

> **Sakarya Üniversitesi Bilgisayar ve Bilişim Bilimleri Fakültesi — Web Programlama Dersi Projesi**

---

## Proje Özeti — Bu Proje ile Neler Yapılabilir?

**FurkanVet**, bir veteriner kliniğinin tüm temel süreçlerini (hizmetler, veteriner hekimler, müsaitlik saatleri, evcil hayvan kayıtları, aşı takvimi, muayene notları ve online randevu yönetimi) tek çatı altında yöneten ASP.NET Core MVC web uygulamasıdır.

Bu sistem ile:
- **Hayvan sahipleri (Üyeler):** Kayıt olup evcil hayvanlarını sisteme ekleyebilir, hayvanlarının geçmiş ve yaklaşan/gecikmiş aşı tarihlerini görebilir, muayene notlarını inceleyebilir ve hizmet süresine göre uygun veteriner/saat seçerek çakışmasız online randevu oluşturabilir.
- **Veteriner hekimler:** Kendilerine gelen randevu taleplerini onaylayabilir veya reddedebilir, tamamlanan muayenelere teşhis/tedavi/reçete notu girebilir, aşı kaydı ekleyip güncelleyebilir ve haftalık müsaitlik saatlerini yönetebilir.
- **Yöneticiler (Admin):** Veterinerleri, hizmetleri, evcil hayvanları, aşı kayıtlarını ve tüm randevuları tek panelden yönetebilir.
- **Harici istemciler ve AI ajanları:** Aynı servis katmanı üzerinden çalışan **REST API** (Swagger destekli) ve **MCP Sunucusu** (`/mcp`) aracılığıyla uygun saatleri sorgulayabilir, aşı takvimini okuyabilir ve doğrudan veritabanına randevu kaydedebilir.

---

## Roller ve Yetkiler (Hangi Rol Neler Yapabilir?)

Sistemde giriş yapmamış ziyaretçilere ek olarak ASP.NET Core Identity ile tanımlı **3 rol** (`Admin`, `Veteriner`, `Uye`) bulunur:

| Özellik / İşlem | Ziyaretçi | Üye (`Uye`) | Veteriner (`Veteriner`) | Yönetici (`Admin`) |
| :--- | :---: | :---: | :---: | :---: |
| Ana sayfa, hizmetler ve veterinerleri görüntüleme | Evet | Evet | Evet | Evet |
| Üye kaydı oluşturma ve giriş yapma | Evet | Evet | Evet | Evet |
| Evcil hayvan ekleme / düzenleme / silme / detay | Hayır | Sadece kendi hayvanları | Sadece detay görüntüleme | Tüm hayvanlar |
| Randevu oluşturma ve iptal etme | Hayır | Sadece kendi hayvanları | Hayır | Tüm randevular |
| Randevu onaylama / reddetme | Hayır | Hayır | Sadece kendi randevuları | Tüm randevular |
| Muayene notu ekleme ve randevu tamamlama | Hayır | Hayır | Sadece kendi randevuları | Tüm randevular |
| Aşı kaydı ekleme / düzenleme / silme | Hayır | Hayır (Sadece kendi aşı takvimini görür) | Evet | Evet |
| Müsaitlik saatlerini yönetme | Hayır | Hayır | Sadece kendi saatleri | Tüm veterinerler |
| Hizmet ve Veteriner CRUD yönetimi | Hayır | Hayır | Hayır | Evet |

### Veri İzolasyonu (IDOR Koruması)
- Bir **Üye**, URL veya API parametresini değiştirse bile başka bir üyenin evcil hayvanına, aşı geçmişine veya randevusuna erişemez (`403 Forbidden`).
- Bir **Veteriner**, başka bir veterinere atanmış randevuyu onaylayamaz, reddedemez, muayene notu ekleyemez ve başka veterinerin müsaitlik saatlerini değiştiremez (`403 Forbidden`).

---

## Sistem Kuralları ve Kısıtlar (Sık Sorulanlar)

### 1. Geçmiş tarihten randevu alınabilir mi?
- **Hayır.** Üyeler geçmiş bir tarih için randevu oluşturamaz (`AppointmentDate < bugün` kontrolü ile `400 Bad Request` hatası döner).
- Bugünün tarihi seçildiğinde dahi geçmişte kalan saat dilimleri uygun saatler listesinde gösterilmez.
- Yalnızca **Admin**, mevcut bir randevuyu düzenlerken kayıt düzeltme amaçlı geçmiş tarihli kaydı güncelleyebilir.

### 2.Parola kuralları neler?
  - **Üye kayıt formunda (`/Account/Register`):** Minimum **6 karakter** zorunludur (6 veya 7 karakterli parola kabul edilir; büyük harf/özel karakter zorunluluğu yoktur).
  - **Sistem / Identity genel ayarı:** Ödev şartnamesindeki Admin şifresinin (`sau` — 3 karakter) çalışabilmesi için ASP.NET Core Identity minimum parola uzunluğu `3` olarak yapılandırılmıştır; ancak normal kullanıcı kayıt formunda `RegisterViewModel` doğrulaması ile en az 6 karakter şartı uygulanır.
  - Her e-posta adresi sistemde benzersiz olmalıdır (`RequireUniqueEmail = true`).

### 3. Randevu çakışma, süre ve müsaitlik kuralları nasıl çalışır?
- Her hizmetin dakika cinsinden bir süresi vardır (ör. 20 dk, 30 dk, 45 dk). Randevunun bitiş saati `Bitiş = Başlangıç + Hizmet Süresi` olarak otomatik hesaplanır.
- Seçilen veterinerin o hizmeti verebilmesi (`VeterinaryService`), seçilen gün ve saat aralığının hem **klinik çalışma saatleri (`09:00 - 18:00`)** hem de **veterinerin o günkü müsaitlik aralığı (`VeterinaryAvailability`)** içinde kalması zorunludur.
- Aynı veterinerde `[StartTime, EndTime)` zaman aralığıyla kesişen aktif bir randevu varsa yeni randevu engellenir (`409 Conflict`).
- **`Reddedildi`** ve **`IptalEdildi`** durumundaki randevular saat aralığını bloke etmez; o saat tekrar alınabilir.
- Aynı anda gelen paralel randevu istekleri `SemaphoreSlim` kilidi ile korunur; çakışan paralel isteklerden yalnızca biri kaydedilir, diğerleri `409 Conflict` alır.

### 4. Aşı takvimi ve tarih kuralları nelerdir?
- Sonraki doz tarihi (`NextDueDate`), uygulama tarihinden (`AppliedDate`) önce olamaz.
- Sonraki doz tarihi geçmişse **`Gecikmiş`**, 30 gün ve daha yakın bir tarihteyse **`Yaklaşıyor`**, 30 günden fazlaysa **`Güncel`**, tekrar dozu yoksa **`Tekrar Yok`** olarak gösterilir.

### 5. İlişkili kayıtlar silinebilir mi?
- Veri bütünlüğünü korumak için (`DeleteBehavior.Restrict` + servis kontrolleri):
  - Randevu veya aşı kaydı bulunan bir **Evcil Hayvan** silinemez (`409 Conflict`).
  - Randevu geçmişi bulunan bir **Hizmet** veya **Veteriner** silinemez (`409 Conflict`); bunun yerine **Pasif** durumuna alınabilir.

---

## Veritabanı Modeli ve ER Diyagramı

Veritabanı Entity Framework Core **Code First** yaklaşımı ve **SQLite** (`furkanvet.db`) ile `AppDbContext` üzerinden yönetilir.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinary : "hesap baglantisi"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinary : "calistirir"
    Clinic ||--o{ Appointment : "ev sahipligi"
    Veterinary ||--o{ VeterinaryService : "verir"
    Service ||--o{ VeterinaryService : "verilir"
    Veterinary ||--o{ VeterinaryAvailability : "musaitlik"
    Pet ||--o{ VaccineRecord : "asi gecmisi"
    Veterinary ||--o{ VaccineRecord : "uygular"
    Pet ||--o{ Appointment : "randevu alir"
    Veterinary ||--o{ Appointment : "bakar"
    Service ||--o{ Appointment : "kapsar"
    Appointment ||--o| ExaminationNote : "muayene notu"
```

### Tablolar ve İlişkiler

| Tablo / Varlık | Açıklama | Temel İlişkiler |
| :--- | :--- | :--- |
| **`ApplicationUser`** (`AspNetUsers`) | Identity kullanıcı tablosu (`Admin`, `Veteriner`, `Uye`). Ad soyad, e-posta, telefon ve hash'li parola tutar. | 1:N `Pet`, 1:0..1 `Veterinary` |
| **`Clinic`** | Klinik adı, adresi, telefonu ve açılış/kapanış saatleri (`09:00 - 18:00`). | 1:N `Service`, `Veterinary`, `Appointment` |
| **`Service`** | Hizmet adı, açıklaması, süresi (dk), ücreti (TL) ve aktiflik durumu. | N:1 `Clinic`, M:N `Veterinary` (`VeterinaryService`) |
| **`Veterinary`** | Veteriner ad soyad, uzmanlık alanı, iletişim bilgileri ve aktiflik durumu. | N:1 `Clinic`, 1:0..1 `ApplicationUser`, 1:N `VeterinaryAvailability` |
| **`VeterinaryService`** | Hangi veterinerin hangi hizmetleri verebildiğini tutan ara tablo. | Bileşik anahtar (`VeterinaryId`, `ServiceId`) |
| **`VeterinaryAvailability`** | Veterinerin haftanın günlerine göre çalışma saat aralıkları (`DayOfWeek`, `StartTime`, `EndTime`). | N:1 `Veterinary` (`Cascade`) |
| **`Pet`** | Evcil hayvan adı, türü, cinsi, cinsiyeti, doğum tarihi, ağırlığı (kg) ve notları. | N:1 `ApplicationUser` (`OwnerId`, `Restrict`) |
| **`VaccineRecord`** | Aşı adı, uygulama tarihi, sonraki doz tarihi ve notlar. | N:1 `Pet` (`Restrict`), N:0..1 `Veterinary` (`SetNull`) |
| **`Appointment`** | Randevu tarihi, başlangıç/bitiş saati, durum (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`) ve notlar. | N:1 `Clinic`, `Pet`, `Veterinary`, `Service` (`Restrict`) |
| **`ExaminationNote`** | Tamamlanan randevular için teşhis, tedavi, reçete ve ek notlar. | 1:1 `Appointment` (`Cascade`) |

---

## Kullanılan Teknolojiler

- **Backend:** .NET 10, ASP.NET Core MVC, C#
- **Veritabanı & ORM:** Entity Framework Core (Code First + Migrations), SQLite, LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri), JWT Bearer, Cookie Auth, CSRF (Anti-Forgery) ve IDOR veri izolasyonu
- **API & Dokümantasyon:** ASP.NET Core Web API, DTO katmanı, Swagger / OpenAPI (`/swagger`)
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` (`2.4.1`) — `/mcp` Streamable HTTP
- **Ortak Servis Katmanı:** MVC, REST API ve MCP ortak servisleri (`IHizmetService`, `IVeterinerService`, `IHayvanService`, `IAsiService`, `IRandevuService`) kullanır.
- **Front-End:** Bootstrap 5, koyu tema CSS (`#171717`, `#222222`, `#292929`, `#C62828`), jQuery Validation
- **Test:** xUnit + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`)

---

## Kurulum, Çalıştırma ve Testler

```powershell
# Paketleri geri yükle
dotnet restore

# Uygulamayı çalıştır (ilk açılışta Migration ve Seed verileri otomatik uygulanır)
dotnet run --project FurkanVet/FurkanVet.csproj

# Otomatik testleri çalıştır (13 birim ve entegrasyon testi)
dotnet test
```

Varsayılan adresler:
- **Web Uygulaması:** `http://localhost:5217`
- **Swagger UI:** `http://localhost:5217/swagger`
- **MCP Endpoint:** `http://localhost:5217/mcp`

---

## Hazır Hesaplar

| Rol | E-posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `b241210083@sakarya.edu.tr` | `sau` |
| **Veteriner** | `ayse.demir@furkanvet.com` | `Vet123!` |
| **Veteriner** | `mehmet.kaya@furkanvet.com` | `Vet123!` |
| **Veteriner** | `zeynep.aksoy@furkanvet.com` | `Vet123!` |
| **Üye** | `ahmet.yilmaz@furkanvet.com` | `Uye123!` |
| **Üye** | `elif.demir@furkanvet.com` | `Uye123!` |

---

## REST API Endpoint Listesi

| Metot | Endpoint | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Herkese Açık | JWT Bearer token üretir |
| `GET` | `/api/services` | Herkese Açık | Aktif hizmetleri DTO olarak listeler |
| `GET` | `/api/veterinarians` | Herkese Açık | Veterinerleri arama, hizmet filtresi ve sayfalama ile listeler |
| `GET` | `/api/veterinarians/{id}` | Herkese Açık | Veteriner detay ve çalışma saatlerini getirir |
| `GET` | `/api/appointments/available?serviceId=1&date=2026-12-23` | Herkese Açık | Hizmet süresine göre uygun veteriner ve boş saatleri döndürür |
| `GET` | `/api/appointments` | Yetkili | Kullanıcının rolüne göre erişebildiği randevuları listeler |
| `POST` | `/api/appointments` | Yetkili | Çakışma kontrolü ile yeni randevu oluşturur (`201` / `409`) |
| `GET` | `/api/pets/{id}/vaccines` | Yetkili | Hayvanın aşı geçmişi ve yaklaşan dozlarını getirir (IDOR korumalı) |

---

## MCP Araçları (`/mcp`)

`/mcp` endpoint'i `ApiOrCookieAuth` politikası ile korunur (`Authorization: Bearer <JWT>` veya Cookie). Kimlik bilgisi `IKullaniciBilgiService` ile doğrulanmış `ClaimsPrincipal` üzerinden alınır.

1. **`uygun_saatler(hizmetId, tarih)`**: Seçilen hizmet ve tarih için uygun veteriner ve boş saatleri döndürür.
2. **`asi_takvimi(hayvanAdi)`**: Kullanıcının hayvanına ait aşı geçmişi, yaklaşan ve gecikmiş dozları getirir (aynı isimde birden fazla hayvan varsa netleştirme seçenekleri sunar).
3. **`randevu_olustur(hayvanId, hizmetId, veterinerId, tarih, saat, notlar?)`**: Müsaitlik, yetkinlik, sahiplik ve çakışma kontrollerini yaparak veritabanına gerçek randevu kaydeder.

---

## Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](ekran-goruntuleri/ana-ekran.png)

### Giriş Ekranı
![Giriş Ekranı](ekran-goruntuleri/1girisyapekrani.png)

### Üye Kayıt Ekranı
![Üye Kayıt Ekranı](ekran-goruntuleri/1kayitolekrani.png)

### Admin Ana Paneli
![Admin Ana Paneli](ekran-goruntuleri/1adminanapanel.png)

### Admin Randevu Yönetimi
![Admin Randevu Yönetimi](ekran-goruntuleri/1adminrandevularekrani.png)

### Veteriner Ana Paneli
![Veteriner Ana Paneli](ekran-goruntuleri/1vetanapanel.png)

### Veteriner Aşı Kayıtları
![Veteriner Aşı Kayıtları](ekran-goruntuleri/1vetasilkayitlari.png)

### Veteriner Müsaitlik Saatleri
![Veteriner Müsaitlik Saatleri](ekran-goruntuleri/1vetmusaitliksaatlerim.png)

### Üye Ana Paneli
![Üye Ana Paneli](ekran-goruntuleri/1uyeanapanel.png)

### Üye Randevularım Ekranı
![Üye Randevularım Ekranı](ekran-goruntuleri/1uyerandevularimekrani.png)

### MCP Araçları Kodu
![MCP Araçları Kodu](ekran-goruntuleri/mcp-kod.png)
