using Microsoft.EntityFrameworkCore;
using PTApp.Models;

namespace PTApp.Data;

// Güvenlik güncellemesi (24.11.2026): eski deneme hesaplarının (…@ptapp.com / 123456) bilgileri
// yabancı birinin eline geçtiği için tüm hesapların e-postası ve şifresi değiştirildi.
// Burada düz şifre YOK, sadece PBKDF2 (ASP.NET Identity V3) hash'leri var.
// Yeni giriş bilgileri sadece proje sahibindeki "Claude outputs/Setly_Yeni_Giris_Bilgileri.txt" dosyasında.
public static class GuvenlikGuncelleme
{
    // kısa ad -> (yeni e-posta, şifre hash'i)
    public static readonly Dictionary<string, (string Eposta, string Hash)> Hesaplar = new()
    {
        ["ahmet"] = ("ahmet.yilmaz@setly.app", "AQAAAAIAAYagAAAAEKIYzNxRkPd6sGtMwh3PauA2rdZjykdN/HAYtI4rsvBB9PqxMAtS/yMNRsMrfjOVqg=="),
        ["elif"] = ("elif.demir@setly.app", "AQAAAAIAAYagAAAAEIEDKB1ODexRumgMVu7rBDf+zaPrY/d77pR3JrPnIjOILOJ1hwjrmSVFzWmOcqk5WQ=="),
        ["mert"] = ("mert.kaya@setly.app", "AQAAAAIAAYagAAAAEOXKDzwPgKR5RpT1RfEeFaKqWtpXadZSXN1HWAa1Hvi/7hkSuhcupjnVERXanBe0uA=="),
        ["can"] = ("can.ozturk@setly.app", "AQAAAAIAAYagAAAAEBc+M1WYrY17n7uVHt3CF8/Oe4QkvH8EzClWJMb1WYJeqy8h8Rw2ZFnYO7uWWBDh3A=="),
        ["zeynep"] = ("zeynep.arslan@setly.app", "AQAAAAIAAYagAAAAEBebE5MWUE8efeA6Ge2iCaaJrQRY9G+Bk4U3Iapcjfuybr7tsDKnw/nuRcEzDZoJEA=="),
        ["burak"] = ("burak.sahin@setly.app", "AQAAAAIAAYagAAAAEEE+LvKPocjVcrXAuNjtZ/9FWH51FI5xg1staOXnvduVTHmypaWtwz6WKIDio9IieQ=="),
        ["ayse"] = ("ayse.koc@setly.app", "AQAAAAIAAYagAAAAEBWwWkNlmj0j+CmLmXLvwfPORmKA9+1xJDCRa50jQOoi0rUy62k7CkMftEnRXRlD1A=="),
        ["bahattin"] = ("bahattin.conkara@setly.app", "AQAAAAIAAYagAAAAEHeKBUBDERt28UB7H6WoQthGXH04Rm+TkqRm2/V01+26zCdEuF+v1GxrpNjvPMST9w=="),
        ["yunus"] = ("yunus.ersoy@setly.app", "AQAAAAIAAYagAAAAEAGHKhso86kQ2SfPBweUi+mBULhJ8MpV4OxUYBwBXMPuEh8LQDQW+zxL1lvJJ5BdIw=="),
    };

    // Örnek veriler eklenirken kullanılır: "ahmet" -> "ahmet.yilmaz@setly.app"
    public static string Eposta(string kisaAd) => Hesaplar[kisaAd].Eposta;
    public static string Hash(string kisaAd) => Hesaplar[kisaAd].Hash;

    // Eski hesaplar dışındaki tüm kullanıcılara (sonradan kaydolanlar) verilen geçici şifrenin hash'i.
    private const string DigerHesaplarHash = "AQAAAAIAAYagAAAAEC+1rkHABRkiwxX+euC9UjEkLhxXVXqFv+sMHAx9MFtATJ+BOL6idoQGI4b6APzaqg==";

    // Uygulama her açıldığında çalışır ama sadece BİR kez iş yapar:
    // veritabanında hâlâ eski "@ptapp.com" hesabı varsa güncelleme yapılmamış demektir.
    public static void Uygula(AppDbContext db)
    {
        var kullanicilar = db.Kullanicilar.ToList();
        var eskiler = Hesaplar.ToDictionary(h => h.Key + "@ptapp.com", h => h.Value);
        if (!kullanicilar.Any(k => eskiler.ContainsKey(k.Eposta.ToLower()))) return; // zaten yapılmış

        foreach (var k in kullanicilar)
        {
            if (eskiler.TryGetValue(k.Eposta.ToLower(), out var yeni))
            {
                k.Eposta = yeni.Eposta;
                k.SifreHash = yeni.Hash;
            }
            else if (!Hesaplar.Values.Any(v => v.Eposta == k.Eposta))
            {
                // Sonradan eklenen hesaplar: e-posta aynı kalır, şifre geçici şifreyle değişir.
                k.SifreHash = DigerHesaplarHash;
            }
        }
        db.SaveChanges();
    }
}
