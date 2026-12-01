using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// Bir veterinerin haftanın bir gününde çalıştığı saat aralığı
public class Musaitlik
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public HaftaGunu Gun { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; }
}
