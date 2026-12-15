using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

// REST API: sayfa değil JSON döner. Entity yerine DTO döndürür.
[ApiController]
[Route("api")]
public class KlinikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly RandevuServisi _randevuServisi;
    private readonly AsiServisi _asiServisi;

    public KlinikApiController(ApplicationDbContext context, UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager, RandevuServisi randevuServisi, AsiServisi asiServisi)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
    }

    // POST /api/token -> e-posta ve şifreyle erişim anahtarı (token) verir.
    // MCP istemcisi (yapay zekâ asistanı) çerez kullanamadığı için bu anahtarla bağlanır.
    [HttpPost("token")]
    public async Task<IActionResult> Token(TokenIstekDto istek)
    {
        _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme; // çerez yerine token üret
        var sonuc = await _signInManager.PasswordSignInAsync(istek.Email, istek.Sifre, isPersistent: false, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            return Unauthorized(new { hata = "E-posta veya şifre hatalı." }); // 401
        }
        return new EmptyResult(); // 200: token cevabı ({ accessToken, expiresIn, ... }) Identity tarafından yazıldı
    }

    // GET /api/veterinerler            -> tüm veterinerler
    // GET /api/veterinerler?hizmetId=1 -> sadece bu hizmeti verenler (LINQ filtresi)
    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinerDto>>> Veterinerler(int? hizmetId)
    {
        var sorgu = _context.Veterinerler.Include(v => v.Hizmetler).AsQueryable();
        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        }

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
            })
            .ToListAsync();
        return Ok(liste); // 200
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    // -> o gün o hizmet için uygun hekimler ve boş saatleri (randevu servisi hesaplar)
    [HttpGet("veterinerler/uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> UygunVeterinerler(int? hizmetId, DateTime? tarih)
    {
        if (!hizmetId.HasValue || !tarih.HasValue)
        {
            return BadRequest(new { hata = "hizmetId ve tarih zorunludur. Örnek: ?hizmetId=1&tarih=2026-12-21" }); // 400
        }

        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);
        if (sonuc == null)
        {
            return NotFound(new { hata = "Hizmet bulunamadı." }); // 404
        }
        return Ok(sonuc); // 200
    }

    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // -> hizmet türüne göre randevu sayısı ve ciro (reddedilenler hariç). Sadece admin.
    [HttpGet("raporlar/hizmetler")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetRaporu(DateTime? baslangic, DateTime? bitis)
    {
        var sorgu = _context.Randevular
            .Include(r => r.Hizmet)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi);
        if (baslangic.HasValue)
        {
            sorgu = sorgu.Where(r => r.Tarih >= baslangic.Value);
        }
        if (bitis.HasValue)
        {
            sorgu = sorgu.Where(r => r.Tarih < bitis.Value.AddDays(1));
        }
        var randevular = await sorgu.ToListAsync();

        // Gruplama ve toplama bellekte: SQLite ondalık (decimal) toplamayı desteklemiyor
        var rapor = randevular
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporDto
            {
                HizmetAdi = g.Key,
                RandevuSayisi = g.Count(),
                Ciro = g.Sum(r => r.Ucret)
            })
            .OrderByDescending(x => x.Ciro)
            .ToList();
        return Ok(rapor); // 200
    }

    // GET /api/evcilhayvanlar/5/asilar -> hayvanın geçmiş ve yaklaşan aşıları. Sadece sahibi.
    [HttpGet("evcilhayvanlar/{id}/asilar")]
    [Authorize(Roles = "Uye")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var takvim = await _asiServisi.AsiTakvimiGetirAsync(id, _userManager.GetUserId(User)!);
        if (takvim == null)
        {
            return NotFound(new { hata = "Evcil hayvan bulunamadı." }); // 404 (başkasının hayvanı da bulunamaz)
        }
        return Ok(takvim); // 200
    }

    // POST /api/randevular -> randevu oluşturur (randevu servisiyle). Sadece üye, kendi hayvanı için.
    [HttpPost("randevular")]
    [Authorize(Roles = "Uye")]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur(RandevuOlusturDto istek)
    {
        // [ApiController] sayesinde eksik alan varsa buraya gelmeden otomatik 400 döner
        string kullaniciId = _userManager.GetUserId(User)!;
        bool hayvanBenim = await _context.EvcilHayvanlar
            .AnyAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == kullaniciId);
        if (!hayvanBenim)
        {
            return NotFound(new { hata = "Evcil hayvan bulunamadı." }); // 404
        }

        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            istek.EvcilHayvanId!.Value, istek.VeterinerId!.Value, istek.HizmetId!.Value, istek.Tarih!.Value);
        if (!sonuc.Basarili)
        {
            return BadRequest(new { hata = sonuc.Hata }); // 400: kural ihlali (çakışma vb.)
        }

        var r = sonuc.Randevu!;
        var dto = new RandevuDto
        {
            Id = r.Id,
            EvcilHayvanId = r.EvcilHayvanId,
            VeterinerId = r.VeterinerId,
            HizmetId = r.HizmetId,
            Tarih = r.Tarih,
            SureDakika = r.SureDakika,
            Ucret = r.Ucret,
            Durum = r.Durum.ToString()
        };
        return Created($"/api/randevular/{r.Id}", dto); // 201
    }
}
