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

    // ---------- Listeleme (Read): herkes sadece görmesi gerekenleri görür ----------
    public async Task<IActionResult> Index()
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (User.IsInRole("Uye"))
        {
            // Üye: sadece kendi hayvanlarının randevuları
            sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == KullaniciId);
        }
        else if (User.IsInRole("Veteriner"))
        {
            // Veteriner: sadece kendisine alınan randevular
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == KullaniciId);
        }
        // Admin: tüm randevular

        var randevular = await sorgu.OrderByDescending(r => r.Tarih).ToListAsync();
        return View(randevular);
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
