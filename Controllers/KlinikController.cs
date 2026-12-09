using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

// Tek klinik var: sadece adı ve çalışma saatleri düzenlenir
[Authorize(Roles = "Admin")]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Edit()
    {
        var klinik = await _context.Klinikler.FirstAsync();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Klinik klinik)
    {
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }
        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        _context.Klinikler.Update(klinik);
        await _context.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}
