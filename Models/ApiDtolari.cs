using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

// DTO (Data Transfer Object): API'nin dışarıya döndürdüğü sade veri sınıfları.
// Entity yerine bunlar döner: sadece gereken alanlar gider, ilişkiler ve gizli alanlar (SahipId vb.) gitmez.

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public List<string> Hizmetler { get; set; } = new List<string>();
}

public class UygunVeterinerDto
{
    public int VeterinerId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public List<string> BosSaatler { get; set; } = new List<string>();
}

public class HizmetRaporDto
{
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public decimal Ciro { get; set; }
}

public class AsiDto
{
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
}

public class AsiTakvimiDto
{
    public string HayvanAdi { get; set; } = string.Empty;
    public List<AsiDto> GecmisAsilar { get; set; } = new List<AsiDto>();
    public List<AsiDto> YaklasanAsilar { get; set; } = new List<AsiDto>();
}

// API'ye gönderilen randevu isteği
public class RandevuOlusturDto
{
    [Required] public int? EvcilHayvanId { get; set; }
    [Required] public int? VeterinerId { get; set; }
    [Required] public int? HizmetId { get; set; }
    [Required] public DateTime? Tarih { get; set; }
}

// API'nin döndürdüğü randevu
public class RandevuDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    public DateTime Tarih { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
}

// Token isteği: MCP istemcisi bu bilgilerle giriş yapıp erişim anahtarı (token) alır
public class TokenIstekDto
{
    [Required] public string Email { get; set; } = string.Empty;
    [Required] public string Sifre { get; set; } = string.Empty;
}
