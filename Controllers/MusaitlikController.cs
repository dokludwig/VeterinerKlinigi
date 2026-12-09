using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class MusaitlikController : Controller
{
    private readonly ApplicationDbContext _context;

    public MusaitlikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // ---------- Listeleme (Read) ----------
    public async Task<IActionResult> Index()
    {
        var musaitlikler = await _context.Musaitlikler
            .Include(m => m.Veteriner)
            .ToListAsync();

        // SQLite saat (TimeSpan) alanına göre sıralayamadığı için sıralama bellekte yapılır
        var sirali = musaitlikler
            .OrderBy(m => m.Veteriner!.AdSoyad)
            .ThenBy(m => m.Gun)
            .ThenBy(m => m.BaslangicSaati)
            .ToList();
        return View(sirali);
    }

    // ---------- Ekleme (Create) ----------
    public async Task<IActionResult> Create()
    {
        await VeterinerleriYukle();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Musaitlik musaitlik)
    {
        await KurallariKontrolEt(musaitlik);
        if (!ModelState.IsValid)
        {
            await VeterinerleriYukle(musaitlik.VeterinerId);
            return View(musaitlik);
        }

        _context.Musaitlikler.Add(musaitlik);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenleme (Update) ----------
    public async Task<IActionResult> Edit(int id)
    {
        var musaitlik = await _context.Musaitlikler.FindAsync(id);
        if (musaitlik == null)
        {
            return NotFound();
        }
        await VeterinerleriYukle(musaitlik.VeterinerId);
        return View(musaitlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Musaitlik musaitlik)
    {
        if (id != musaitlik.Id)
        {
            return NotFound();
        }

        await KurallariKontrolEt(musaitlik);
        if (!ModelState.IsValid)
        {
            await VeterinerleriYukle(musaitlik.VeterinerId);
            return View(musaitlik);
        }

        _context.Musaitlikler.Update(musaitlik);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Silme (Delete) ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var musaitlik = await _context.Musaitlikler.FindAsync(id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        _context.Musaitlikler.Remove(musaitlik);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcı metotlar ----------

    // Saat kuralları: bitiş başlangıçtan sonra olmalı, klinik saatleri içinde kalmalı,
    // aynı veterinerin aynı gündeki başka bir aralığıyla çakışmamalı
    private async Task KurallariKontrolEt(Musaitlik musaitlik)
    {
        if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
        {
            ModelState.AddModelError(nameof(musaitlik.BitisSaati), "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

        var klinik = await _context.Klinikler.FirstAsync();
        if (musaitlik.BaslangicSaati < klinik.AcilisSaati || musaitlik.BitisSaati > klinik.KapanisSaati)
        {
            ModelState.AddModelError(string.Empty,
                $"Saatler klinik çalışma saatleri içinde olmalıdır ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}).");
            return;
        }

        var ayniGundekiler = await _context.Musaitlikler
            .Where(m => m.VeterinerId == musaitlik.VeterinerId && m.Gun == musaitlik.Gun && m.Id != musaitlik.Id)
            .ToListAsync();

        // İki aralık çakışır: biri bitmeden diğeri başlıyorsa
        bool cakisma = ayniGundekiler.Any(m =>
            musaitlik.BaslangicSaati < m.BitisSaati && m.BaslangicSaati < musaitlik.BitisSaati);
        if (cakisma)
        {
            ModelState.AddModelError(string.Empty, "Bu veterinerin o gün için çakışan bir müsaitlik aralığı var.");
        }
    }

    // Formdaki veteriner açılır listesi için
    private async Task VeterinerleriYukle(int? seciliId = null)
    {
        var veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad", seciliId);
    }
}
