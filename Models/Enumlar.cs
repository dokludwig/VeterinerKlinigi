using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Sayılar C#'taki DayOfWeek ile aynı (Pazar = 0)
public enum HaftaGunu
{
    Pazar = 0,
    Pazartesi = 1,
    [Display(Name = "Salı")] Sali = 2,
    [Display(Name = "Çarşamba")] Carsamba = 3,
    [Display(Name = "Perşembe")] Persembe = 4,
    Cuma = 5,
    Cumartesi = 6
}

public enum RandevuDurumu
{
    Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3
}
