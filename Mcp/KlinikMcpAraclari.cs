using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// MCP araçları: bir yapay zekâ asistanının (Claude Desktop, VS Code vb.) çağırabileceği fonksiyonlar.
// Kurallar burada yazılmaz; MVC sayfaları ve REST API ile AYNI servisler (RandevuServisi, AsiServisi) çağrılır.
// MCP ucu sadece token ile giriş yapmış ÜYELERE açıktır (Program.cs: MapMcp + RequireAuthorization).
[McpServerToolType]
public static class KlinikMcpAraclari
{
    // İsteği gönderen üyenin Id'si (token'dan gelir)
    private static string KullaniciId(IHttpContextAccessor http)
    {
        return http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    }

    // ---------- 1) Hizmetleri listele (okuma) ----------
    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte verilen hizmetleri Id, süre ve ücretleriyle listeler.")]
    public static async Task<string> HizmetleriListele(ApplicationDbContext context)
    {
        var hizmetler = await context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return string.Join("\n", hizmetler.Select(h => $"Id {h.Id}: {h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} TL)"));
    }

    // ---------- 2) Uygun saatler (okuma) ----------
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen gün ve hizmet için boş olan veteriner hekimleri ve başlangıç saatlerini listeler.")]
    public static async Task<string> UygunSaatler(
        RandevuServisi randevuServisi,
        [Description("Hizmetin Id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        if (!DateTime.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            return "Tarih anlaşılamadı. yyyy-MM-dd biçiminde yazın.";
        }

        var sonuc = await randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);
        if (sonuc == null)
        {
            return "Hizmet bulunamadı.";
        }
        if (sonuc.Count == 0)
        {
            return $"{gun:dd.MM.yyyy} günü bu hizmet için boş saat yok.";
        }
        return string.Join("\n", sonuc.Select(v =>
            $"{v.AdSoyad} (veterinerId {v.VeterinerId}): {string.Join(", ", v.BosSaatler)}"));
    }

    // ---------- 3) Aşı takvimi (okuma, sadece kendi hayvanı) ----------
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
    public static async Task<string> AsiTakvimi(
        ApplicationDbContext context,
        AsiServisi asiServisi,
        IHttpContextAccessor http,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        string kullaniciId = KullaniciId(http);

        // Sadece bu kullanıcının hayvanları arasında ada göre ara
        var hayvanlar = await context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();
        var hayvan = hayvanlar.FirstOrDefault(h => h.Ad.Equals(hayvanAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (hayvan == null)
        {
            return $"\"{hayvanAdi}\" adında bir hayvanınız bulunamadı.";
        }

        var takvim = await asiServisi.AsiTakvimiGetirAsync(hayvan.Id, kullaniciId);
        if (takvim == null || takvim.GecmisAsilar.Count == 0)
        {
            return $"{hayvan.Ad} için aşı kaydı yok.";
        }

        string yaklasan = takvim.YaklasanAsilar.Count == 0
            ? "Yaklaşan aşı yok."
            : string.Join("\n", takvim.YaklasanAsilar.Select(a => $"- {a.AsiAdi}: {a.SonrakiDozTarihi:dd.MM.yyyy}"));
        string gecmis = string.Join("\n", takvim.GecmisAsilar.Select(a => $"- {a.AsiAdi}: {a.YapildigiTarih:dd.MM.yyyy}"));

        return $"{takvim.HayvanAdi}\nYaklaşan aşılar:\n{yaklasan}\nGeçmiş aşılar:\n{gecmis}";
    }

    // ---------- 4) Randevu oluştur (VERİ YAZAN araç) ----------
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Uygun değilse nedenini açıklar.")]
    public static async Task<string> RandevuOlustur(
        ApplicationDbContext context,
        RandevuServisi randevuServisi,
        IHttpContextAccessor http,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Veterinerin Id'si (uygun_saatler aracından)")] int veterinerId,
        [Description("Hizmetin Id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Tarih ve saat, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-21 09:30")] string tarihSaat)
    {
        string kullaniciId = KullaniciId(http);

        var hayvanlar = await context.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();
        var hayvan = hayvanlar.FirstOrDefault(h => h.Ad.Equals(hayvanAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (hayvan == null)
        {
            return $"\"{hayvanAdi}\" adında bir hayvanınız bulunamadı.";
        }

        if (!DateTime.TryParse(tarihSaat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih))
        {
            return "Tarih anlaşılamadı. yyyy-MM-dd HH:mm biçiminde yazın.";
        }

        // Kurallar (çakışma, müsaitlik vb.) randevu servisinde: sayfadaki ve API'deki ile aynı
        var sonuc = await randevuServisi.RandevuOlusturAsync(hayvan.Id, veterinerId, hizmetId, tarih);
        if (!sonuc.Basarili)
        {
            return $"Randevu oluşturulamadı: {sonuc.Hata}";
        }

        return $"Randevu oluşturuldu (No: {sonuc.Randevu!.Id}). {hayvan.Ad}, {tarih:dd.MM.yyyy HH:mm}. " +
               "Durum: Bekliyor (veteriner veya admin onayı bekleniyor).";
    }
}
