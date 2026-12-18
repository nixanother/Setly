using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

public class HesapController : Controller
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<Kullanici> _hasher = new();
    private readonly IWebHostEnvironment _env;

    public HesapController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // ---------- Giriş ----------

    public IActionResult Giris(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(string eposta, string sifre, string? returnUrl = null)
    {
        var kullanici = _db.Kullanicilar.FirstOrDefault(k => k.Eposta == (eposta ?? "").Trim().ToLower());

        if (kullanici == null ||
            _hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, sifre ?? "") == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.Eposta = eposta;
            return View();
        }

        await OturumAc(kullanici);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return PanelineGit(kullanici);
    }

    // ---------- Kayıt ----------

    public IActionResult Kayit()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(string adSoyad, string eposta, string sifre, string rol, string? unvan, string? uzmanlik)
    {
        eposta = (eposta ?? "").Trim().ToLower();

        if (string.IsNullOrWhiteSpace(adSoyad))
            ModelState.AddModelError("", "Ad soyad boş olamaz.");
        if (!eposta.Contains('@'))
            ModelState.AddModelError("", "Geçerli bir e-posta gir.");
        if (string.IsNullOrEmpty(sifre) || sifre.Length < 6)
            ModelState.AddModelError("", "Şifre en az 6 karakter olmalı.");
        if (rol != "Koc" && rol != "Musteri")
            ModelState.AddModelError("", "Hesap türünü seç.");
        if (_db.Kullanicilar.Any(k => k.Eposta == eposta))
            ModelState.AddModelError("", "Bu e-postayla zaten bir hesap var.");

        if (!ModelState.IsValid)
        {
            ViewBag.AdSoyad = adSoyad;
            ViewBag.Eposta = eposta;
            ViewBag.Rol = rol;
            return View();
        }

        var kullanici = new Kullanici { Eposta = eposta, Rol = rol };

        if (rol == "Koc")
        {
            var koc = new Koc
            {
                AdSoyad = adSoyad.Trim(),
                Unvan = unvan?.Trim() ?? "",
                Uzmanlik = uzmanlik?.Trim() ?? ""
            };
            _db.Koclar.Add(koc);
            _db.SaveChanges();
            kullanici.KocId = koc.KocId;
        }
        else
        {
            var musteri = new Musteri { AdSoyad = adSoyad.Trim() };
            _db.Musteriler.Add(musteri);
            _db.SaveChanges();
            kullanici.MusteriId = musteri.MusteriId;
        }

        kullanici.SifreHash = _hasher.HashPassword(kullanici, sifre);
        _db.Kullanicilar.Add(kullanici);
        _db.SaveChanges();

        await OturumAc(kullanici);
        return PanelineGit(kullanici);
    }

    // ---------- Çıkış ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // ---------- Hesap ayarları: ad, e-posta, şifre ----------

    [Authorize]
    public IActionResult Ayarlar()
    {
        var kullanici = _db.Kullanicilar.Find(User.KullaniciId());
        if (kullanici == null) return NotFound();
        ViewBag.Eposta = kullanici.Eposta;
        ViewBag.AdSoyad = User.Identity?.Name;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> AdGuncelle(string? adSoyad)
    {
        adSoyad = adSoyad?.Trim() ?? "";
        if (adSoyad.Length < 2 || adSoyad.Length > 60)
        {
            TempData["Hata"] = "Ad soyad 2-60 karakter arasında olmalı.";
            return RedirectToAction(nameof(Ayarlar));
        }

        if (User.KocId() is int kocId && _db.Koclar.Find(kocId) is Koc koc) koc.AdSoyad = adSoyad;
        else if (User.MusteriId() is int musteriId && _db.Musteriler.Find(musteriId) is Musteri musteri) musteri.AdSoyad = adSoyad;
        _db.SaveChanges();

        await Oturum.YenileAsync(HttpContext, _db); // menüdeki isim de güncellensin
        TempData["Mesaj"] = "Adın güncellendi.";
        return RedirectToAction(nameof(Ayarlar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult EpostaGuncelle(string? eposta, string? sifre)
    {
        var kullanici = _db.Kullanicilar.Find(User.KullaniciId());
        if (kullanici == null) return NotFound();
        eposta = (eposta ?? "").Trim().ToLower();

        if (_hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, sifre ?? "") == PasswordVerificationResult.Failed)
            TempData["Hata"] = "Şifren yanlış, e-posta değiştirilmedi.";
        else if (!eposta.Contains('@') || eposta.Length > 100)
            TempData["Hata"] = "Geçerli bir e-posta gir.";
        else if (_db.Kullanicilar.Any(k => k.Eposta == eposta && k.KullaniciId != kullanici.KullaniciId))
            TempData["Hata"] = "Bu e-postayla başka bir hesap var.";
        else
        {
            kullanici.Eposta = eposta;
            _db.SaveChanges();
            TempData["Mesaj"] = "E-posta adresin güncellendi. Bir dahaki girişte yeni adresi kullan.";
        }
        return RedirectToAction(nameof(Ayarlar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult SifreGuncelle(string? mevcut, string? yeni, string? yeniTekrar)
    {
        var kullanici = _db.Kullanicilar.Find(User.KullaniciId());
        if (kullanici == null) return NotFound();

        if (_hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, mevcut ?? "") == PasswordVerificationResult.Failed)
            TempData["Hata"] = "Mevcut şifren yanlış.";
        else if (string.IsNullOrEmpty(yeni) || yeni.Length < 6)
            TempData["Hata"] = "Yeni şifre en az 6 karakter olmalı.";
        else if (yeni != yeniTekrar)
            TempData["Hata"] = "Yeni şifreler birbiriyle aynı değil.";
        else
        {
            kullanici.SifreHash = _hasher.HashPassword(kullanici, yeni);
            _db.SaveChanges();
            TempData["Mesaj"] = "Şifren değiştirildi 🔒";
        }
        return RedirectToAction(nameof(Ayarlar));
    }

    // ---------- Hesabı sil (geri alınamaz) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> HesapSil(string? sifre, string? onay)
    {
        var kullanici = _db.Kullanicilar.Find(User.KullaniciId());
        if (kullanici == null) return NotFound();
        if (kullanici.Rol == "Admin")
        {
            TempData["Hata"] = "Yönetici hesabı silinemez.";
            return RedirectToAction(nameof(Ayarlar));
        }

        if (_hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, sifre ?? "") == PasswordVerificationResult.Failed)
        {
            TempData["Hata"] = "Şifren yanlış, hesap silinmedi.";
            return RedirectToAction(nameof(Ayarlar));
        }
        if ((onay ?? "").Trim().ToUpper() != "SİL" && (onay ?? "").Trim().ToUpper() != "SIL")
        {
            TempData["Hata"] = "Onaylamak için kutuya SİL yazmalısın.";
            return RedirectToAction(nameof(Ayarlar));
        }

        var dosyalar = HesapSilici.Sil(_db, kullanici);
        foreach (var yol in dosyalar) DosyaSil(yol);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Mesaj"] = "Hesabın ve tüm verilerin silindi. Görüşmek üzere 👋";
        return RedirectToAction("Index", "Home");
    }

    // Sadece kullanıcıların yüklediği (/uploads/...) dosyaları siler, örnek görsellere dokunmaz
    private void DosyaSil(string? webYolu)
    {
        if (string.IsNullOrEmpty(webYolu) || !webYolu.StartsWith("/uploads/")) return;
        var tamYol = Path.Combine(_env.WebRootPath, webYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        try { if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol); } catch { }
    }

    public IActionResult ErisimYok()
    {
        return View();
    }

    // ---------- Yardımcılar ----------

    private Task OturumAc(Kullanici kullanici) => Oturum.AcAsync(HttpContext, _db, kullanici);

    // Girişten sonra kişisel panoya (ana sayfa) git
    private IActionResult PanelineGit(Kullanici kullanici) =>
        kullanici.Rol == "Admin" ? RedirectToAction("Index", "Admin") : RedirectToAction("Index", "Home");
}
