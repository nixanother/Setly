using PTApp.Data;
using PTApp.Models;

namespace PTApp.Yardimci;

// Bildirim oluşturmak için tek yer. SaveChanges'i çağıran metot yapar.
public static class Bildirimci
{
    public static void Ekle(AppDbContext db, int aliciId, int? gonderenId, string tur, string metin, string? link, string? ozet = null)
    {
        if (gonderenId != null && aliciId == gonderenId) return; // kendine bildirim gönderme

        // Aynı kişi aynı şeyi tekrar yaptıysa (beğen-geri al-beğen) ikinci bildirimi oluşturma
        if (tur is "Begeni" or "Takip" &&
            db.Bildirimler.Any(b => b.AliciId == aliciId && b.GonderenId == gonderenId && b.Tur == tur && b.Link == link))
            return;

        if (ozet != null && ozet.Length > 80) ozet = ozet[..80] + "…";

        db.Bildirimler.Add(new Bildirim
        {
            AliciId = aliciId,
            GonderenId = gonderenId,
            Tur = tur,
            Metin = metin,
            Ozet = ozet,
            Link = link,
            Tarih = DateTime.Now,
            Okundu = false
        });
    }

    // Koç / müşteri numarasından hesap numarasını bul
    public static int? KocHesabi(AppDbContext db, int kocId) =>
        db.Kullanicilar.Where(k => k.KocId == kocId).Select(k => (int?)k.KullaniciId).FirstOrDefault();

    public static int? MusteriHesabi(AppDbContext db, int musteriId) =>
        db.Kullanicilar.Where(k => k.MusteriId == musteriId).Select(k => (int?)k.KullaniciId).FirstOrDefault();
}
