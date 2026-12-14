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

    // İki zaman aralığı çakışıyor mu? Biri bitmeden diğeri başlıyorsa çakışır (hizmet süresi dahil)
    private static bool Cakisiyor(DateTime baslangic, DateTime bitis, Randevu r)
    {
        return baslangic < r.Tarih.AddMinutes(r.SureDakika) && r.Tarih < bitis;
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
        var oGunkuRandevular = await HekiminGunlukRandevulari(veterinerId, tarih);
        var cakisan = oGunkuRandevular.FirstOrDefault(r => Cakisiyor(baslangic, bitis, r));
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

    // Seçilen gün ve hizmet için, o hizmeti veren hekimlerin boş başlangıç saatleri (30 dk aralıklarla).
    // Hizmet bulunamazsa null döner. REST API ve MCP aracı bu metodu kullanır.
    public async Task<List<UygunVeterinerDto>?> UygunSaatleriGetirAsync(int hizmetId, DateTime gun)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return null;
        }

        var haftaGunu = (HaftaGunu)(int)gun.DayOfWeek;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

        // Bu hizmeti verebilen hekimler (LINQ ile filtreleme)
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var sonuc = new List<UygunVeterinerDto>();
        foreach (var veteriner in veterinerler)
        {
            var randevular = await HekiminGunlukRandevulari(veteriner.Id, gun);
            var bosSaatler = new List<string>();

            foreach (var musaitlik in veteriner.Musaitlikler.Where(m => m.Gun == haftaGunu).OrderBy(m => m.BaslangicSaati))
            {
                // Çalışma aralığını 30 dakikalık adımlarla dolaş; hizmet süresi aralığa sığmalı
                for (var saat = musaitlik.BaslangicSaati; saat + sure <= musaitlik.BitisSaati; saat += TimeSpan.FromMinutes(30))
                {
                    var baslangic = gun.Date + saat;
                    var bitis = baslangic + sure;
                    bool dolu = randevular.Any(r => Cakisiyor(baslangic, bitis, r));
                    if (!dolu && baslangic > DateTime.Now)
                    {
                        bosSaatler.Add(saat.ToString(@"hh\:mm"));
                    }
                }
            }

            if (bosSaatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto { VeterinerId = veteriner.Id, AdSoyad = veteriner.AdSoyad, BosSaatler = bosSaatler });
            }
        }
        return sonuc;
    }

    // Hekimin o günkü randevuları (reddedilenler saati kapatmaz)
    private async Task<List<Randevu>> HekiminGunlukRandevulari(int veterinerId, DateTime gun)
    {
        DateTime gunBasi = gun.Date;
        DateTime gunSonu = gunBasi.AddDays(1);
        return await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && r.Tarih >= gunBasi && r.Tarih < gunSonu
                        && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();
    }
}
