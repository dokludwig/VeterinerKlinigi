# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci No:** B241200302
* **Ad Soyad:** Murat Cihan KARAHASANOĞLU
* **Ders Grubu:** A Grubu
* **GitHub:** https://github.com/dokludwig/VeterinerKlinigi

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevidir. ASP.NET Core MVC (.NET 10) ile geliştirilmiş, tek klinikli bir veteriner kliniği randevu ve hasta takip sistemidir.

* **Admin**, kliniğin çalışma saatlerini, hizmetleri (süre ve ücretleriyle), veteriner hekimleri ve hekimlerin müsaitlik saatlerini yönetir.
* **Hayvan sahipleri** üye olur, evcil hayvanlarını ve aşı kayıtlarını tutar, hekimin müsaitliğine göre randevu alır.
* **Veteriner hekimler** kendilerine alınan randevuları onaylar veya reddeder, tamamlanan randevulara muayene notu girer.
* Randevu kuralları (hekimin hizmeti vermesi, çalışma saatleri, hizmet süresi dahil çakışma kontrolü) tek bir **servis katmanında** yazılıdır. MVC sayfaları, REST API ve MCP sunucusu aynı servisi kullanır.

## Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10) · C# · Entity Framework Core (Code First, Migration) · LINQ · SQLite · ASP.NET Core Identity · Bootstrap 5 · jQuery Validation · ModelContextProtocol.AspNetCore (MCP C# SDK)

## Kurulum ve Çalıştırma

Gereksinim: .NET 10 SDK.

```bash
git clone https://github.com/dokludwig/VeterinerKlinigi
cd VeterinerKlinigi
dotnet run --launch-profile https
```

* Veritabanı (`app.db`) ilk çalıştırmada migration'lardan otomatik oluşur (`Database.MigrateAsync`). Elle komut çalıştırmaya gerek yoktur.
* Roller ve admin hesabı uygulama açılırken otomatik eklenir.
* Visual Studio'da `VeterinerKlinigi.slnx` dosyası açılıp **https** profiliyle çalıştırılabilir.

| Rol | Hesap | Nasıl oluşur |
| --- | --- | --- |
| Admin | b241200302@sakarya.edu.tr / sau | Uygulama açılırken otomatik |
| Veteriner | Admin tarafından eklenir | Veterinerler sayfasında e-posta ve şifresiyle |
| Üye | Herkes | Üye Ol sayfasından; kayıt olan herkes Üye rolü alır |

## Roller ve Yetkiler

| İşlem | Admin | Veteriner | Üye |
| --- | --- | --- | --- |
| Klinik ayarları, hizmet, veteriner, müsaitlik CRUD | ✓ | | |
| Evcil hayvan ve aşı kaydı CRUD | | | ✓ (sadece kendi hayvanları) |
| Randevu alma | | | ✓ |
| Randevu onaylama / reddetme | ✓ (tümü) | ✓ (sadece kendi randevuları) | |
| Muayene notu girme | | ✓ (sadece kendi randevuları) | |
| Randevu iptal / silme | ✓ (tümü) | | ✓ (kendi ileri tarihli randevuları) |

Yetkilendirme iki katmanlıdır:

* **Rol kontrolü:** `[Authorize(Roles = "...")]` ile sayfayı hangi rolün açabileceği belirlenir.
* **Kayıt (sahiplik) kontrolü:** Her sorguya giriş yapan kullanıcının şartı eklenir (`h.SahipId == KullaniciId`, `r.Veteriner.KullaniciId == KullaniciId`). Adres çubuğunda Id değiştirilse bile başka bir kullanıcının hayvanı veya randevusu getirilmez, `404` döner.

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers ||--o| Veteriner : "giriş hesabı"
    Veteriner ||--o{ Musaitlik : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler (HizmetVeteriner)"
    EvcilHayvan ||--o{ AsiKaydi : "aşı kayıtları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "randevuları"

    AspNetUsers {
        string Id PK
        string Email
        string PasswordHash
    }
    Klinik {
        int Id PK
        string Ad
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string KullaniciId FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateTime DogumTarihi
        double Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime Tarih
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

* **Bire-çok ilişkiler:** Bir üyenin birçok hayvanı, bir hayvanın birçok aşı kaydı ve randevusu, bir veterinerin birçok müsaitlik aralığı ve randevusu olur.
* **Çoka-çok ilişki:** Bir veteriner birçok hizmet verir, bir hizmeti birçok veteriner verebilir. Ara tablo (`HizmetVeteriner`) Entity Framework tarafından oluşturulur.
* **Klinik** tablosu tek kayıt tutar (klinik adı ve çalışma saatleri); ilk migration ile `HasData` sayesinde eklenir.
* **Randevu**, oluşturulduğu andaki hizmet süresini ve ücretini ayrıca saklar; hizmetin fiyatı sonradan değişse de eski randevu bozulmaz.
* **Durum** alanı: Bekliyor → Onaylandı / Reddedildi → Tamamlandı (muayene notu girilince).
* Randevusu olan hizmet, veteriner veya hayvan silinemez (`DeleteBehavior.Restrict` ve silmeden önce kontrol).
* `AspNetUsers` ve diğer `AspNet*` tabloları ASP.NET Core Identity tarafından oluşturulur (kullanıcılar ve roller).

## Proje Yapısı

| Klasör / Dosya | İçerik |
| --- | --- |
| `Controllers/` | MVC controller'ları ve `KlinikApiController` (REST API) |
| `Services/` | `RandevuServisi` (randevu kuralları, uygun saatler), `AsiServisi` (aşı takvimi) |
| `Mcp/` | `KlinikMcpAraclari` (MCP araçları) |
| `Models/` | Veritabanı modelleri, form modelleri (ViewModel) ve API DTO'ları |
| `Data/` | `ApplicationDbContext`, `VeriBaslatici` (roller ve admin), migration'lar |
| `Views/` | Razor sayfaları |
| `Program.cs` | Servislerin ve middleware'lerin ayarlandığı başlangıç noktası |

## Ekran Görüntüleri

**Admin – Hizmetler**

![Hizmetler](docs/hizmetler.png)

**Üye – Randevu alma** (sağda hekimlerin verdiği hizmetler ve çalışma saatleri)

![Randevu Al](docs/randevu-al.png)

**Üye – Randevularım**

![Üye randevuları](docs/randevular-uye.png)

**Veteriner – Randevularım** (onay/red ve muayene notu)

![Veteriner randevuları](docs/randevular-veteriner.png)

**Üye – Hayvanlarım**

![Hayvanlarım](docs/hayvanlarim.png)

**Üye – Aşı kayıtları** (yaklaşan doz etiketiyle)

![Aşı kayıtları](docs/asi-kayitlari.png)

**Üye – Aşı ekleme**

![Aşı ekle](docs/asi-ekle.png)

## REST API

Tüm uçlar `Controllers/KlinikApiController.cs` içindedir. API entity yerine **DTO** döndürür (`Models/ApiDtolari.cs`) ve uygun HTTP durum kodlarını kullanır. Filtreleme ve raporlama LINQ ile yapılır.

| Metot | Uç nokta | Açıklama | Yetki | Durum kodları |
| --- | --- | --- | --- | --- |
| GET | `/api/veterinerler` | Tüm veterinerler; `?hizmetId=1` ile sadece o hizmeti verenler | Herkes | 200 |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21` | Seçilen gün ve hizmet için uygun hekimler ve boş saatleri | Herkes | 200, 400, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=...&bitis=...` | Hizmet türüne göre randevu sayısı ve ciro | Admin | 200, 401, 403 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Hayvanın geçmiş ve yaklaşan aşıları | Hayvanın sahibi | 200, 401, 404 |
| POST | `/api/randevular` | Randevu oluşturur (randevu servisi ile) | Üye | 201, 400, 401, 404 |
| POST | `/api/token` | E-posta ve şifreyle erişim anahtarı (MCP istemcisi için) | Herkes | 200, 401 |

### Örnek: Uygun hekimler ve saatler

İstek:

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
```

Cevap (`200 OK`):

```json
[
  {
    "veterinerId": 1,
    "adSoyad": "Murat Karahasanoğlu",
    "bosSaatler": ["09:00", "09:30", "10:00", "10:30", "11:30", "13:00", "13:30", "14:00",
                   "14:30", "15:00", "15:30", "16:00", "16:30", "17:00", "17:30"]
  }
]
```

11:00 listede yoktur, çünkü o saatte hekimin randevusu vardır. 12:00–13:00 arası hekimin çalışma saatleri dışındadır.

![API cevabı](docs/api-uygun-saatler.png)

Eksik parametreyle istek (`GET /api/veterinerler/uygun`) → `400 Bad Request`:

```json
{ "hata": "hizmetId ve tarih zorunludur. Örnek: ?hizmetId=1&tarih=2026-12-21" }
```

### Örnek: Randevu oluşturma

İstek (üye girişi gerekir):

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 1, "veterinerId": 1, "hizmetId": 1, "tarih": "2026-12-21T09:30" }
```

Başarılı cevap → `201 Created`:

```json
{
  "id": 2,
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "tarih": "2026-12-21T09:30:00",
  "sureDakika": 15,
  "ucret": 350.50,
  "durum": "Bekliyor"
}
```

Aynı saate ikinci istek → `400 Bad Request` (servisteki çakışma kuralı):

```json
{ "hata": "Bu saatte hekimin başka bir randevusu var (09:30 - 09:45)." }
```

## MCP Sunucusu (Yapay Zekâ Entegrasyonu)

Uygulama, bir yapay zekâ asistanının (Claude Desktop, VS Code vb.) çağırabileceği bir **MCP sunucusu** içerir. Uç nokta: `https://localhost:7142/mcp` (Streamable HTTP). Araçlar `Mcp/KlinikMcpAraclari.cs` içindedir.

| Araç | Açıklama | Tür |
| --- | --- | --- |
| `hizmetleri_listele` | Hizmetleri Id, süre ve ücretleriyle listeler | Okuma |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekimleri ve saatleri listeler | Okuma |
| `asi_takvimi(hayvanAdi)` | Kullanıcının hayvanının geçmiş ve yaklaşan aşıları | Okuma |
| `randevu_olustur(hayvanAdi, veterinerId, hizmetId, tarihSaat)` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Veri yazan** |

* **Aynı servis katmanı:** Araçlar iş kuralı içermez; MVC sayfaları ve REST API ile aynı `RandevuServisi` ve `AsiServisi` metotlarını çağırır.
* **Yetkilendirme:** `/mcp` ucu sadece token ile giriş yapmış **Üye** rolündeki kullanıcılara açıktır (`MapMcp("/mcp").RequireAuthorization(...)`). Token'sız istek `401` alır.
* **Sadece ilgili kullanıcının verisi:** Araçlar kullanıcıyı token'dan tanır; hayvanlar yalnızca o kullanıcının hayvanları arasında aranır. Başka bir kullanıcının hayvanının adı yazılsa bile "bulunamadı" döner.

### Bağlanma (MCP Inspector ile test)

1. Token al (üye hesabıyla):
   ```http
   POST /api/token
   Content-Type: application/json

   { "email": "uye@test.com", "sifre": "123" }
   ```
   Cevaptaki `accessToken` değeri 1 saat geçerlidir.
2. MCP Inspector'ı başlat: proje klasöründeki `mcp-inspector.cmd` (veya `npx @modelcontextprotocol/inspector`).
3. Inspector'da sunucu ekle: Transport **Streamable HTTP**, URL `https://localhost:7142/mcp`, başlık `Authorization: Bearer <accessToken>`.

**Bağlantı**

![MCP Inspector bağlantı](docs/mcp-inspector-baglanti.png)

**`asi_takvimi` aracı** ("Kara'nın aşıları ne zaman?")

![asi_takvimi](docs/mcp-asi-takvimi.png)

**`uygun_saatler` aracı**

![uygun_saatler](docs/mcp-uygun-saatler.png)

**`randevu_olustur` aracı** (veri yazan araç)

![randevu_olustur](docs/mcp-randevu-olustur.png)

## Ödev Gereksinimleri

| Gereksinim | Karşılığı |
| --- | --- |
| Klinik çalışma saatleri, hizmetler (süre, ücret) | Klinik Ayarları, Hizmetler sayfaları |
| Hekim uzmanlıkları, verebildiği hizmetler, müsaitlik saatleri | Veterinerler ve Müsaitlikler sayfaları |
| Üyelik, birden fazla evcil hayvan, aşı kayıtları | Üye Ol, Hayvanlarım, Aşı Kayıtları |
| Müsaitlik ve çakışma kontrollü randevu (süre dahil) | `RandevuServisi.RandevuOlusturAsync` |
| Onay mekanizması (Bekliyor → Onaylandı/Reddedildi) | Randevular sayfası, admin ve ilgili veteriner |
| Muayene notu | Veteriner, onaylanmış randevuya not girer |
| Tüm temel varlıklar için CRUD | Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu (+ Müsaitlik) |
| İstemci ve sunucu tarafı validation | jQuery Validation + `ModelState.IsValid` ve servis kuralları |
| En az üç rol, admin paneli, kayıt sayfası | Admin, Veteriner, Üye |
| Id değiştirerek başkasının verisine erişilememesi | Sahiplik kontrollü sorgular, `404` |
| LINQ kullanan REST API, DTO, HTTP kodları | `KlinikApiController` |
| En az 3 araçlı, biri veri yazan, yetkili MCP sunucusu | `KlinikMcpAraclari` (4 araç), token ile yetkilendirme |
