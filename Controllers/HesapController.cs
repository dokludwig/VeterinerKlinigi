using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public HesapController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // GET: /Hesap/Kayit  -> boş formu gösterir
    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    // POST: /Hesap/Kayit  -> formu kaydeder
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = new IdentityUser { UserName = model.Email, Email = model.Email };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);

        if (sonuc.Succeeded)
        {
            // Kayıt sayfasından gelen herkes "Uye" rolü alır
            await _userManager.AddToRoleAsync(kullanici, "Uye");
            await _signInManager.SignInAsync(kullanici, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
        {
            ModelState.AddModelError(string.Empty, hata.Description);
        }
        return View(model);
    }
}
