using Microsoft.EntityFrameworkCore;
using PTApp.Models;

namespace PTApp.Data;

// Bir hesabı ve ona bağlı her şeyi (gönderi, beğeni, yorum, takip, bildirim,
// müşteriyse programı/ilerlemesi/antrenmanları, koçsa rutinleri) veritabanından siler.
// Sıra önemli: SQL Server'da bazı ilişkiler otomatik silinmiyor (NoAction), o yüzden önce bağlı kayıtlar siliniyor.
public static class HesapSilici
{
    // Silinen hesabın yüklediği fotoğrafların yollarını döndürür (dosyaları controller siler)
    public static List<string> Sil(AppDbContext db, Kullanici k)
    {
        var dosyalar = new List<string>();
        var id = k.KullaniciId;

        using var islem = db.Database.BeginTransaction();

        // Sosyal kısım
        var gonderiIdler = db.Gonderiler.Where(g => g.KullaniciId == id).Select(g => g.GonderiId).ToList();
        dosyalar.AddRange(db.Gonderiler.Where(g => g.KullaniciId == id && g.GorselYolu != null).Select(g => g.GorselYolu!).ToList());

        db.Bildirimler.Where(b => b.AliciId == id || b.GonderenId == id).ExecuteDelete();
        db.Mesajlar.Where(m => m.AliciId == id || m.GonderenId == id).ExecuteDelete();
        db.Takipler.Where(t => t.TakipEdenId == id || t.TakipEdilenId == id).ExecuteDelete();
        db.Begeniler.Where(b => b.KullaniciId == id || gonderiIdler.Contains(b.GonderiId)).ExecuteDelete();
        db.Yorumlar.Where(y => y.KullaniciId == id || gonderiIdler.Contains(y.GonderiId)).ExecuteDelete();
        db.Gonderiler.Where(g => g.KullaniciId == id).ExecuteDelete();

        // Müşteri tarafı
        if (k.MusteriId is int mId)
        {
            db.Programlar.Where(p => p.MusteriId == mId).ExecuteDelete();
            db.Ilerlemeler.Where(i => i.MusteriId == mId).ExecuteDelete();
            db.AntrenmanKayitlari.Where(a => a.MusteriId == mId).ExecuteDelete();
            db.KoclukTalepleri.Where(t => t.MusteriId == mId).ExecuteDelete();
            var foto = db.Musteriler.Where(m => m.MusteriId == mId).Select(m => m.ProfilFoto).FirstOrDefault();
            if (foto != null) dosyalar.Add(foto);
        }

        // Koç tarafı: sporcuları silinmez, sadece koçsuz kalırlar
        if (k.KocId is int kId)
        {
            db.Musteriler.Where(m => m.SecilenKocId == kId).ExecuteUpdate(s => s.SetProperty(m => m.SecilenKocId, (int?)null));
            db.Programlar.Where(p => p.KocId == kId).ExecuteDelete();
            db.KoclukTalepleri.Where(t => t.KocId == kId).ExecuteDelete();
            dosyalar.AddRange(db.Rutinler.Where(r => r.KocId == kId && r.GorselYolu != null).Select(r => r.GorselYolu!).ToList());
            db.Rutinler.Where(r => r.KocId == kId).ExecuteDelete();
            var foto = db.Koclar.Where(x => x.KocId == kId).Select(x => x.ProfilFoto).FirstOrDefault();
            if (foto != null) dosyalar.Add(foto);
        }

        db.Kullanicilar.Where(x => x.KullaniciId == id).ExecuteDelete();
        if (k.MusteriId is int m2) db.Musteriler.Where(m => m.MusteriId == m2).ExecuteDelete();
        if (k.KocId is int k2) db.Koclar.Where(x => x.KocId == k2).ExecuteDelete();

        islem.Commit();
        db.ChangeTracker.Clear();
        return dosyalar;
    }

    // Adında verilen kelimelerin hepsi geçen hesapları bulur ve siler (örn. "mustafa", "lenk").
    // Büyük/küçük harf ve fazladan boşluk fark etmez. Bulamazsa hiçbir şey yapmaz.
    public static void AdaGoreSil(AppDbContext db, string kelime1, string kelime2)
    {
        kelime1 = kelime1.ToLower(); kelime2 = kelime2.ToLower();
        var musteriIdler = db.Musteriler.Where(m => m.AdSoyad.ToLower().Contains(kelime1) && m.AdSoyad.ToLower().Contains(kelime2)).Select(m => m.MusteriId).ToList();
        var kocIdler = db.Koclar.Where(x => x.AdSoyad.ToLower().Contains(kelime1) && x.AdSoyad.ToLower().Contains(kelime2)).Select(x => x.KocId).ToList();
        var hesaplar = db.Kullanicilar
            .Where(u => (u.MusteriId != null && musteriIdler.Contains(u.MusteriId.Value)) || (u.KocId != null && kocIdler.Contains(u.KocId.Value)))
            .ToList();
        foreach (var h in hesaplar) Sil(db, h);
    }
}
