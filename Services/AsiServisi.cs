using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Aşı takvimi tek yerde: REST API ve MCP aracı bu sınıfı kullanır
public class AsiServisi
{
    private readonly ApplicationDbContext _context;

    public AsiServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // Hayvanın geçmiş ve yaklaşan aşıları. Hayvan bu kullanıcıya ait değilse null döner.
    public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string sahipId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == sahipId);
        if (hayvan == null)
        {
            return null;
        }

        var bugun = DateTime.Today;
        return new AsiTakvimiDto
        {
            HayvanAdi = hayvan.Ad,
            GecmisAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiDto { AsiAdi = a.AsiAdi, YapildigiTarih = a.YapildigiTarih, SonrakiDozTarihi = a.SonrakiDozTarihi })
                .ToList(),
            YaklasanAsilar = hayvan.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiDto { AsiAdi = a.AsiAdi, YapildigiTarih = a.YapildigiTarih, SonrakiDozTarihi = a.SonrakiDozTarihi })
                .ToList()
        };
    }
}
