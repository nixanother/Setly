using PTApp.Models;

namespace PTApp.Data;

// Admin (yönetici) hesabı: veritabanında hiç yönetici yoksa bir tane oluşturur.
// Kodda düz şifre YOK, sadece PBKDF2 hash'i var. Giriş bilgisi proje sahibinin
// "Claude outputs/Setly_Yeni_Giris_Bilgileri.txt" dosyasında.
public static class YoneticiHesabi
{
    public const string Eposta = "yonetici@setly.app";
    private const string SifreHash = "AQAAAAIAAYagAAAAEHP9y2WcenEUvpMFMOYwNjSP/eHWmrLVzikNtfyd/sy/Y8+Z42SEM4/+873XM2WY1g==";

    public static void Olustur(AppDbContext db)
    {
        if (db.Kullanicilar.Any(k => k.Rol == "Admin")) return;
        if (db.Kullanicilar.Any(k => k.Eposta == Eposta)) return;
        db.Kullanicilar.Add(new Kullanici { Eposta = Eposta, Rol = "Admin", SifreHash = SifreHash });
        db.SaveChanges();
    }
}
