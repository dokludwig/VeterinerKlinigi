using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    // Hayvanın sahibi (formdan gelmez, giriş yapan kullanıcı atanır)
    [ValidateNever]
    public string SahipId { get; set; } = string.Empty;
    public IdentityUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
