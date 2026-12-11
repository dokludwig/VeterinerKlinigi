using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Randevu servisinin sonucu: ya oluşan randevu ya da hata mesajı
public class RandevuSonucu
{
    public Randevu? Randevu { get; set; }
    public string? Hata { get; set; }
    public bool Basarili => Hata == null;
}

// Randevu iş kuralları TEK YERDE: MVC sayfaları, REST API ve MCP araçları bu sınıfı kullanır
public class RandevuServisi
{
    private readonly ApplicationDbContext _context;

    public RandevuServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // Kuralları kontrol eder, uygunsa randevuyu "Bekliyor" durumunda kaydeder
    public async Task<RandevuSonucu> RandevuOlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarih)
    {
        // ---------- Kayıtlar var mı? ----------
        if (!await _context.EvcilHayvanlar.AnyAsync(h => h.Id == evcilHayvanId))
        {
            return new RandevuSonucu { Hata = "Evcil hayvan bulunamadı." };
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return new RandevuSonucu { Hata = "Hizmet bulunamadı." };
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
        {
            return new RandevuSonucu { Hata = "Veteriner bulunamadı." };
        }

        // ---------- Kural 1: Hekim bu hizmeti veriyor mu? ----------
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
        {
            return new RandevuSonucu { Hata = $"{veteriner.AdSoyad} \"{hizmet.Ad}\" hizmetini vermiyor." };
        }

        // ---------- Kural 2: Geçmiş tarihe randevu alınamaz ----------
        if (tarih <= DateTime.Now)
        {
            return new RandevuSonucu { Hata = "Geçmiş bir tarihe randevu alınamaz." };
        }

        // Randevunun başlangıç ve bitişi (hizmet süresi dahil)
        DateTime baslangic = tarih;
        DateTime bitis = tarih.AddMinutes(hizmet.SureDakika);

        // ---------- Kural 3: Hekim o gün, o saatlerde çalışıyor mu? ----------
        var gun = (HaftaGunu)(int)tarih.DayOfWeek;
        var musaitlikler = await _context.Musaitlikler
            .Where(m => m.VeterinerId == veterinerId && m.Gun == gun)
            .ToListAsync();

        if (musaitlikler.Count == 0)
        {
            return new RandevuSonucu { Hata = $"{veteriner.AdSoyad} bu gün çalışmıyor." };
        }

        // Randevunun tamamı (başlangıç + süre) bir çalışma aralığına sığmalı
        bool musait = musaitlikler.Any(m =>
            baslangic.TimeOfDay >= m.BaslangicSaati && bitis.TimeOfDay <= m.BitisSaati);
        if (!musait)
        {
            var saatler = string.Join(", ", musaitlikler
                .OrderBy(m => m.BaslangicSaati)
                .Select(m => $"{m.BaslangicSaati:hh\\:mm}-{m.BitisSaati:hh\\:mm}"));
            return new RandevuSonucu
            {
                Hata = $"Seçilen saat hekimin çalışma saatleri dışında. Bu günkü saatleri: {saatler}. " +
                       $"Hizmet süresi ({hizmet.SureDakika} dk) ile birlikte bu aralığa sığmalıdır."
            };
        }

        // ---------- Kural 4: Hekimin başka randevusuyla çakışıyor mu? ----------
        DateTime gunBasi = tarih.Date;
        DateTime gunSonu = gunBasi.AddDays(1);
        var oGunkuRandevular = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && r.Tarih >= gunBasi && r.Tarih < gunSonu
                        && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        // İki randevu çakışır: biri bitmeden diğeri başlıyorsa (süreler dahil)
        var cakisan = oGunkuRandevular.FirstOrDefault(r =>
            baslangic < r.Tarih.AddMinutes(r.SureDakika) && r.Tarih < bitis);
        if (cakisan != null)
        {
            return new RandevuSonucu
            {
                Hata = $"Bu saatte hekimin başka bir randevusu var " +
                       $"({cakisan.Tarih:HH:mm} - {cakisan.Tarih.AddMinutes(cakisan.SureDakika):HH:mm})."
            };
        }

        // ---------- Tüm kurallar tamam: randevuyu kaydet ----------
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Tarih = tarih,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };
        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return new RandevuSonucu { Randevu = randevu };
    }
}
