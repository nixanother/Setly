using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using PTApp.Data;
using PTApp.Models;

namespace PTApp.Yardimci;

// Giriş çerezini oluşturur. İsim değişince de çağrılır ki menüde yeni isim görünsün.
public static class Oturum
{
    public static async Task AcAsync(HttpContext http, AppDbContext db, Kullanici kullanici)
    {
        string adSoyad = kullanici.Rol switch
        {
            "Admin" => "Setly Yönetici",
            "Koc" => db.Koclar.Find(kullanici.KocId)?.AdSoyad ?? "",
            _ => db.Musteriler.Find(kullanici.MusteriId)?.AdSoyad ?? ""
        };

        var bilgiler = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, kullanici.KullaniciId.ToString()),
            new Claim(ClaimTypes.Name, adSoyad),
            new Claim(ClaimTypes.Role, kullanici.Rol)
        };
        if (kullanici.KocId != null) bilgiler.Add(new Claim("KocId", kullanici.KocId.ToString()!));
        if (kullanici.MusteriId != null) bilgiler.Add(new Claim("MusteriId", kullanici.MusteriId.ToString()!));

        var kimlik = new ClaimsIdentity(bilgiler, CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(kimlik));
    }

    // Giriş yapmış kullanıcının çerezini veritabanındaki güncel bilgilerle yeniler
    public static async Task YenileAsync(HttpContext http, AppDbContext db)
    {
        var id = http.User.KullaniciId();
        var kullanici = id == null ? null : db.Kullanicilar.Find(id);
        if (kullanici != null) await AcAsync(http, db, kullanici);
    }
}
