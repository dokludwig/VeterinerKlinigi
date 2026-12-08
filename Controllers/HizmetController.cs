using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetController(ApplicationDbContext context)
    {
        _context = context;
    }

    // ---------- Listeleme (Read) ----------
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    // ---------- Ekleme (Create) ----------
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Düzenleme (Update) ----------
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Silme (Delete) ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }

        if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
