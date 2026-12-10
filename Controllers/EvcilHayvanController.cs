using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Üye sadece KENDİ hayvanlarını görür ve yönetir
[Authorize(Roles = "Uye")]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public EvcilHayvanController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Giriş yapan kullanıcının Id'si
    private string KullaniciId => _userManager.GetUserId(User)!;

    // Hayvanı sadece sahibi giriş yapan kullanıcıysa getirir, değilse null döner.
    // Adres çubuğunda id değiştirilse bile başkasının hayvanı gelmez.
    private async Task<EvcilHayvan?> HayvaniGetir(int id)
    {
        return await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == KullaniciId);
    }

    // ---------- Listeleme (Read) ----------
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _context.EvcilHayvanlar
            .Where(h => h.SahipId == KullaniciId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    // ---------- Detay + aşı kayıtları ----------
    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == KullaniciId);
        if (hayvan == null)
        {
            return NotFound();
        }
        return View(hayvan);
    }

    // ---------- Ekleme (Create) ----------
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateTime.Today)
        {
            ModelState.AddModelError(nameof(hayvan.DogumTarihi), "Doğum tarihi ileri bir tarih olamaz.");
        }
        if (!ModelState.IsValid)
        {
            return View(hayvan);
        }

        hayvan.SahipId = KullaniciId; // Sahip her zaman giriş yapan kullanıcı
        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenleme (Update) ----------
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
        {
            return NotFound();
        }
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvan model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        // Önce veritabanındaki kaydı sahiplik kontrolüyle getir
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
        {
            return NotFound();
        }

        if (model.DogumTarihi > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi ileri bir tarih olamaz.");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Sadece formdaki alanları kopyala (SahipId değiştirilemez)
        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Silme (Delete) ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await HayvaniGetir(id);
        if (hayvan == null)
        {
            return NotFound();
        }

        if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = "Bu hayvanın randevuları olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları da birlikte silinir
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
