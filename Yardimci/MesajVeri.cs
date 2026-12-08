using System.Security.Claims;
using PTApp.Data;

namespace PTApp.Yardimci;

// Kim kiminle mesajlaşabilir? Sadece koç ile kendi sporcuları.
public static class MesajVeri
{
    // Giriş yapan kullanıcının mesajlaşabileceği hesapların numaraları
    public static List<int> Muhataplar(AppDbContext db, ClaimsPrincipal user)
    {
        if (user.KocId() is int kocId)
        {
            var musteriIdler = db.Musteriler.Where(m => m.SecilenKocId == kocId).Select(m => m.MusteriId).ToList();
            return db.Kullanicilar.Where(k => k.MusteriId != null && musteriIdler.Contains(k.MusteriId.Value))
                .Select(k => k.KullaniciId).ToList();
        }
        if (user.MusteriId() is int musteriId)
        {
            var kocu = db.Musteriler.Where(m => m.MusteriId == musteriId).Select(m => m.SecilenKocId).FirstOrDefault();
            if (kocu is int k && Bildirimci.KocHesabi(db, k) is int kocHesabi) return new List<int> { kocHesabi };
        }
        return new List<int>();
    }

    public static bool IzinliMi(AppDbContext db, ClaimsPrincipal user, int digerId) =>
        Muhataplar(db, user).Contains(digerId);

    // Menüdeki rozet için okunmamış mesaj sayısı
    public static int Okunmamis(AppDbContext db, int? benId) =>
        benId == null ? 0 : db.Mesajlar.Count(m => m.AliciId == benId && !m.Okundu);
}
