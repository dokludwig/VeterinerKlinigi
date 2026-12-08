using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinerController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // ---------- Listeleme (Read) ----------
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // ---------- Ekleme (Create) ----------
    public async Task<IActionResult> Create()
    {
        await HizmetleriYukle();
        return View(new VeterinerViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await HizmetleriYukle();
            return View(model);
        }

        // 1) Veterinerin giriş hesabını oluştur ve Veteriner rolü ver
        var kullanici = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            await HizmetleriYukle();
            return View(model);
        }
        await _userManager.AddToRoleAsync(kullanici, "Veteriner");

        // 2) Veteriner kaydını seçilen hizmetlerle birlikte oluştur
        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            UzmanlikAlani = model.UzmanlikAlani,
            KullaniciId = kullanici.Id,
            Hizmetler = await _context.Hizmetler
                .Where(h => model.SecilenHizmetIdleri.Contains(h.Id))
                .ToListAsync()
        };
        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        TempData["Mesaj"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenleme (Update) ----------
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        var model = new VeterinerViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            SecilenHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await HizmetleriYukle();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerViewModel model)
    {
        // Düzenlemede e-posta ve şifre değiştirilmiyor, bu iki alanın doğrulamasını kaldır
        ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.Sifre));

        if (id != model.Id)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            await HizmetleriYukle();
            return View(model);
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.UzmanlikAlani = model.UzmanlikAlani;

        // Hizmet listesini formda seçilenlerle değiştir
        veteriner.Hizmetler.Clear();
        var secilenHizmetler = await _context.Hizmetler
            .Where(h => model.SecilenHizmetIdleri.Contains(h.Id))
            .ToListAsync();
        foreach (var hizmet in secilenHizmetler)
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Silme (Delete) ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner == null)
        {
            return NotFound();
        }

        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        // Önce veteriner kaydını, sonra giriş hesabını sil
        var kullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();
        if (kullanici != null)
        {
            await _userManager.DeleteAsync(kullanici);
        }

        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki hizmet kutucukları için tüm hizmetleri View'a gönderir
    private async Task HizmetleriYukle()
    {
        ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }
}
