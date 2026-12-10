using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Aşı kayıtları hayvanın detay sayfasından yönetilir; üye sadece kendi hayvanının kayıtlarına erişir
[Authorize(Roles = "Uye")]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AsiKaydiController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // Hayvan giriş yapan kullanıcıya mı ait?
    private async Task<EvcilHayvan?> HayvaniGetir(int evcilHayvanId)
    {
        return await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == KullaniciId);
    }

    // Aşı kaydını, hayvanı giriş yapan kullanıcıya aitse getirir
    private async Task<AsiKaydi?> AsiyiGetir(int id)
    {
        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == KullaniciId);
    }

    // ---------- Ekleme (Create) ----------
    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        var hayvan = await HayvaniGetir(evcilHayvanId);
        if (hayvan == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = hayvan.Id, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydi asi)
    {
        var hayvan = await HayvaniGetir(asi.EvcilHayvanId);
        if (hayvan == null)
        {
            return NotFound();
        }

        TarihleriKontrolEt(asi);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(asi);
        }

        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    // ---------- Düzenleme (Update) ----------
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await AsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiKaydi model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var asi = await AsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        TarihleriKontrolEt(model);
        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            return View(model);
        }

        asi.AsiAdi = model.AsiAdi;
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;

        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    // ---------- Silme (Delete) ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await AsiyiGetir(id);
        if (asi == null)
        {
            return NotFound();
        }

        int hayvanId = asi.EvcilHayvanId;
        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
    }

    // Sonraki doz, aşının yapıldığı tarihten sonra olmalı
    private void TarihleriKontrolEt(AsiKaydi asi)
    {
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi.Value <= asi.YapildigiTarih)
        {
            ModelState.AddModelError(nameof(asi.SonrakiDozTarihi), "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        }
    }
}
