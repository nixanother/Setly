using PTApp.Data;
using PTApp.Models;

namespace PTApp.Yardimci;

// Hem Sosyal hem Ana Sayfa'da kullanılan ortak veri metotları
public static class SosyalVeri
{
    // Kullanıcı numaralarından ad, fotoğraf, rol bilgisi toplar (koç ve müşteri tabloları ayrı olduğu için)
    public static Dictionary<int, SosyalKisi> KisileriGetir(AppDbContext db, IEnumerable<int> kullaniciIdler)
    {
        var idler = kullaniciIdler.Distinct().ToList();
        var hesaplar = db.Kullanicilar.Where(k => idler.Contains(k.KullaniciId)).ToList();

        var kocIdler = hesaplar.Where(h => h.KocId != null).Select(h => h.KocId!.Value).ToList();
        var musteriIdler = hesaplar.Where(h => h.MusteriId != null).Select(h => h.MusteriId!.Value).ToList();
        var koclar = db.Koclar.Where(k => kocIdler.Contains(k.KocId)).ToDictionary(k => k.KocId);
        var musteriler = db.Musteriler.Where(m => musteriIdler.Contains(m.MusteriId)).ToDictionary(m => m.MusteriId);

        var sonuc = new Dictionary<int, SosyalKisi>();
        foreach (var h in hesaplar)
        {
            var kisi = new SosyalKisi { KullaniciId = h.KullaniciId, Rol = h.Rol, KocId = h.KocId, MusteriId = h.MusteriId };
            if (h.KocId != null && koclar.TryGetValue(h.KocId.Value, out var koc))
            {
                kisi.Ad = koc.AdSoyad;
                kisi.Foto = koc.ProfilFoto;
                kisi.AltBaslik = string.IsNullOrWhiteSpace(koc.Unvan) ? "Koç" : koc.Unvan;
                kisi.Biyografi = koc.Tanitim;
            }
            else if (h.MusteriId != null && musteriler.TryGetValue(h.MusteriId.Value, out var musteri))
            {
                kisi.Ad = musteri.AdSoyad;
                kisi.Foto = musteri.ProfilFoto;
                kisi.AltBaslik = "Sporcu";
                kisi.Biyografi = musteri.Biyografi;
            }
            else
            {
                kisi.Ad = h.Eposta.Split('@')[0];
            }
            sonuc[h.KullaniciId] = kisi;
        }
        return sonuc;
    }

    // "Kimi takip etsem?": henüz takip etmediğim, en çok takipçisi olan kişiler
    public static List<SosyalKisi> OnerilenKisiler(AppDbContext db, int? benId, int adet = 5)
    {
        var takipEttiklerim = benId == null
            ? new List<int>()
            : db.Takipler.Where(t => t.TakipEdenId == benId).Select(t => t.TakipEdilenId).ToList();

        var adaylar = db.Kullanicilar
            .Where(k => k.KullaniciId != benId && k.Rol != "Admin" && !takipEttiklerim.Contains(k.KullaniciId))
            .Select(k => k.KullaniciId)
            .ToList();

        var takipciSayilari = db.Takipler
            .Where(t => adaylar.Contains(t.TakipEdilenId))
            .GroupBy(t => t.TakipEdilenId)
            .Select(g => new { Id = g.Key, Sayi = g.Count() })
            .ToList()
            .ToDictionary(x => x.Id, x => x.Sayi);

        var secilen = adaylar.OrderByDescending(id => takipciSayilari.GetValueOrDefault(id)).Take(adet).ToList();
        var kisiler = KisileriGetir(db, secilen);
        return secilen.Where(kisiler.ContainsKey).Select(id => kisiler[id]).ToList();
    }
}
