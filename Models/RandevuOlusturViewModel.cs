using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Randevu alma formu (süre, ücret ve durum formdan gelmez, servis hesaplar)
public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat seçiniz.")]
    [Display(Name = "Tarih / Saat")]
    public DateTime? Tarih { get; set; }
}
