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

    // ---------- Kayıt ----------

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

    // ---------- Giriş ----------

    // returnUrl: giriş yapmadan açılmaya çalışılan sayfa (girişten sonra oraya dönülür)
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Sadece kendi sitemizdeki bir adrese yönlendir
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    // ---------- Çıkış ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- Yetkisiz erişim ----------

    // Rolü yetmeyen biri korumalı bir sayfayı açmaya çalışınca buraya gelir
    public IActionResult ErisimEngellendi()
    {
        return View();
    }
}
