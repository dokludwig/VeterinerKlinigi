using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Bir veterinerin haftanın bir gününde çalıştığı saat aralığı
public class Musaitlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public HaftaGunu Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; }
}
