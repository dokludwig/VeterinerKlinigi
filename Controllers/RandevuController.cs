using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin,Veteriner,Uye")]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RandevuServisi _randevuServisi;

    public RandevuController(ApplicationDbContext context, UserManager<IdentityUser> userManager, RandevuServisi randevuServisi)
    {
        _context = context;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // Giriş yapan kişinin görmeye yetkili olduğu randevular.
    // Listeleme, detay, onay, red, not ve silme işlemlerinin HEPSİ bu sorgudan geçer.
    private IQueryable<Randevu> YetkiliRandevular()
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            return sorgu; // Admin: tüm randevular
        }
        if (User.IsInRole("Veteriner"))
        {
            return sorgu.Where(r => r.Veteriner!.KullaniciId == KullaniciId); // sadece kendisine alınanlar
        }
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == KullaniciId); // üye: sadece kendi hayvanlarınınki
    }

    // ---------- Listeleme (Read) ----------
    public async Task<IActionResult> Index()
    {
        var randevular = await YetkiliRandevular().OrderByDescending(r => r.Tarih).ToListAsync();
        return View(randevular);
    }

    // ---------- Detay (Read) ----------
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }
        return View(randevu);
    }

    // ---------- Randevu alma (Create) - sadece üye ----------
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Create()
    {
        if (!await _context.EvcilHayvanlar.AnyAsync(h => h.SahipId == KullaniciId))
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvan");
        }

        await FormListeleriniYukle();
        var model = new RandevuOlusturViewModel { Tarih = DateTime.Today.AddDays(1).AddHours(10) };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FormListeleriniYukle();
            return View(model);
        }

        // Seçilen hayvan gerçekten bu üyenin mi?
        bool hayvanBenim = await _context.EvcilHayvanlar
            .AnyAsync(h => h.Id == model.EvcilHayvanId && h.SahipId == KullaniciId);
        if (!hayvanBenim)
        {
            return NotFound();
        }

        // Tüm kurallar serviste kontrol edilir
        var sonuc = await _randevuServisi.RandevuOlusturAsync(
            model.EvcilHayvanId!.Value, model.VeterinerId!.Value, model.HizmetId!.Value, model.Tarih!.Value);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            await FormListeleriniYukle();
            return View(model);
        }

        TempData["Mesaj"] = "Randevunuz oluşturuldu. Onay bekliyor.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Onay / Red (Update) - admin veya ilgili veteriner ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Onayla(int id)
    {
        return await DurumDegistir(id, RandevuDurumu.Onaylandi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Reddet(int id)
    {
        return await DurumDegistir(id, RandevuDurumu.Reddedildi);
    }

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum)
    {
        // Veteriner başkasının randevusunu getiremez (YetkiliRandevular filtresi)
        var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece bekleyen randevular onaylanabilir veya reddedilebilir.";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = yeniDurum == RandevuDurumu.Onaylandi ? "Randevu onaylandı." : "Randevu reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Muayene notu (Update) - sadece ilgili veteriner ----------
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu sadece onaylanmış randevulara girilebilir.";
            return RedirectToAction(nameof(Index));
        }
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> MuayeneNotu(int id, string? muayeneNotu)
    {
        var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }
        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu sadece onaylanmış randevulara girilebilir.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            ModelState.AddModelError(string.Empty, "Muayene notu boş olamaz.");
            return View(randevu);
        }

        randevu.MuayeneNotu = muayeneNotu;
        randevu.Durum = RandevuDurumu.Tamamlandi; // not girilen randevu tamamlanmış sayılır
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- İptal / Silme (Delete) - üye kendi randevusunu, admin hepsini ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        // Üye sadece ileri tarihli ve henüz sonuçlanmamış randevusunu iptal edebilir
        bool iptalEdilebilir = randevu.Tarih > DateTime.Now
            && (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi);
        if (User.IsInRole("Uye") && !iptalEdilebilir)
        {
            TempData["Hata"] = "Sadece ileri tarihli, bekleyen veya onaylanmış randevular iptal edilebilir.";
            return RedirectToAction(nameof(Index));
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki açılır listeler ve veteriner bilgi tablosu için
    private async Task FormListeleriniYukle()
    {
        var hayvanlar = await _context.EvcilHayvanlar
            .Where(h => h.SahipId == KullaniciId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");

        var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} TL)" }),
            "Id", "Metin");

        var veterinerler = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad");
        ViewBag.VeterinerBilgileri = veterinerler;
    }
}
