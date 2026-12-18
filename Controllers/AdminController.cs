using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

// Yönetim paneli: sadece "Admin" rolündeki hesap girebilir
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AdminController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // ---------- Genel bakış ----------
    public IActionResult Index()
    {
        var bugun = DateTime.Today;
        var basla = bugun.AddDays(-13);
        var gonderiGunleri = _db.Gonderiler.Where(g => g.Tarih >= basla).Select(g => g.Tarih).ToList()
            .GroupBy(t => t.Date).ToDictionary(g => g.Key, g => g.Count());
        var antrenmanGunleri = _db.AntrenmanKayitlari.Where(a => a.Tarih >= basla).Select(a => a.Tarih).ToList()
            .GroupBy(t => t.Date).ToDictionary(g => g.Key, g => g.Count());

        var model = new AdminPano
        {
            KullaniciSayisi = _db.Kullanicilar.Count(k => k.Rol != "Admin"),
            KocSayisi = _db.Koclar.Count(),
            SporcuSayisi = _db.Musteriler.Count(),
            GonderiSayisi = _db.Gonderiler.Count(),
            YorumSayisi = _db.Yorumlar.Count(),
            MesajSayisi = _db.Mesajlar.Count(),
            AntrenmanSayisi = _db.AntrenmanKayitlari.Count(),
            BekleyenTalep = _db.KoclukTalepleri.Count(t => t.Durum == "Beklemede"),
            IletisimSayisi = _db.IletisimMesajlari.Count(),
            Gunler = Enumerable.Range(0, 14).Select(i => basla.AddDays(i))
                .Select(g => (g, gonderiGunleri.GetValueOrDefault(g), antrenmanGunleri.GetValueOrDefault(g))).ToList(),
            SonIletisim = _db.IletisimMesajlari.OrderByDescending(m => m.Tarih).Take(4).ToList(),
        };

        // En aktif sporcular (antrenman sayısına göre)
        var enAktif = _db.AntrenmanKayitlari.GroupBy(a => a.MusteriId)
            .Select(g => new { g.Key, Sayi = g.Count() }).OrderByDescending(x => x.Sayi).Take(5).ToList();
        var adlar = _db.Musteriler.Where(m => enAktif.Select(x => x.Key).Contains(m.MusteriId)).ToDictionary(m => m.MusteriId, m => m.AdSoyad);
        model.EnAktifler = enAktif.Where(x => adlar.ContainsKey(x.Key)).Select(x => (adlar[x.Key], x.Sayi)).ToList();
        return View(model);
    }

    // ---------- Kullanıcılar ----------
    public IActionResult Kullanicilar(string? q, string? rol)
    {
        var hesaplar = _db.Kullanicilar.Where(k => k.Rol != "Admin").ToList();
        var kisiler = SosyalVeri.KisileriGetir(_db, hesaplar.Select(h => h.KullaniciId));
        var gonderiSayilari = _db.Gonderiler.GroupBy(g => g.KullaniciId).Select(g => new { g.Key, S = g.Count() }).ToDictionary(x => x.Key, x => x.S);
        var koclar = _db.Koclar.ToDictionary(k => k.KocId);
        var sporcuSayilari = _db.Musteriler.Where(m => m.SecilenKocId != null).GroupBy(m => m.SecilenKocId!.Value)
            .Select(g => new { g.Key, S = g.Count() }).ToDictionary(x => x.Key, x => x.S);
        var musteriler = _db.Musteriler.ToDictionary(m => m.MusteriId);

        var satirlar = hesaplar.Select(h =>
        {
            var k = kisiler[h.KullaniciId];
            string detay = h.Rol == "Koc"
                ? $"{sporcuSayilari.GetValueOrDefault(h.KocId ?? 0)} sporcu"
                : h.MusteriId is int mid && musteriler.TryGetValue(mid, out var m) && m.SecilenKocId is int kid && koclar.TryGetValue(kid, out var koc)
                    ? "Koçu: " + koc.AdSoyad : "Koçu yok";
            return new AdminKullanici { Kisi = k, Eposta = h.Eposta, Detay = detay, GonderiSayisi = gonderiSayilari.GetValueOrDefault(h.KullaniciId) };
        });

        if (rol == "Koc" || rol == "Musteri") satirlar = satirlar.Where(s => s.Kisi.Rol == rol);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var ara = q.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));
            satirlar = satirlar.Where(s => s.Kisi.Ad.ToLower(new System.Globalization.CultureInfo("tr-TR")).Contains(ara) || s.Eposta.Contains(ara));
        }

        ViewBag.Q = q; ViewBag.Rol = rol;
        return View(satirlar.OrderBy(s => s.Kisi.Rol).ThenBy(s => s.Kisi.Ad).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult KullaniciSil(int id)
    {
        var hesap = _db.Kullanicilar.Find(id);
        if (hesap == null || hesap.Rol == "Admin")
        {
            TempData["Hata"] = "Bu hesap silinemez.";
            return RedirectToAction(nameof(Kullanicilar));
        }
        var ad = SosyalVeri.KisileriGetir(_db, new[] { id }).GetValueOrDefault(id)?.Ad ?? hesap.Eposta;
        foreach (var yol in HesapSilici.Sil(_db, hesap)) DosyaSil(yol);
        TempData["Mesaj"] = $"{ad} hesabı ve tüm verileri silindi.";
        return RedirectToAction(nameof(Kullanicilar));
    }

    // ---------- Gönderiler (içerik denetimi) ----------
    public IActionResult Gonderiler()
    {
        var gonderiler = _db.Gonderiler.OrderByDescending(g => g.Tarih).Take(100).ToList();
        var kisiler = SosyalVeri.KisileriGetir(_db, gonderiler.Select(g => g.KullaniciId));
        var idler = gonderiler.Select(g => g.GonderiId).ToList();
        var begeni = _db.Begeniler.Where(b => idler.Contains(b.GonderiId)).GroupBy(b => b.GonderiId).Select(g => new { g.Key, S = g.Count() }).ToDictionary(x => x.Key, x => x.S);
        var yorum = _db.Yorumlar.Where(y => idler.Contains(y.GonderiId)).GroupBy(y => y.GonderiId).Select(g => new { g.Key, S = g.Count() }).ToDictionary(x => x.Key, x => x.S);
        var model = gonderiler.Where(g => kisiler.ContainsKey(g.KullaniciId)).Select(g => new GonderiKart
        {
            Gonderi = g,
            Yazar = kisiler[g.KullaniciId],
            BegeniSayisi = begeni.GetValueOrDefault(g.GonderiId),
            YorumSayisi = yorum.GetValueOrDefault(g.GonderiId)
        }).ToList();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GonderiSil(int id)
    {
        var g = _db.Gonderiler.Find(id);
        if (g != null)
        {
            _db.Begeniler.Where(b => b.GonderiId == id).ExecuteDelete();
            _db.Yorumlar.Where(y => y.GonderiId == id).ExecuteDelete();
            DosyaSil(g.GorselYolu);
            _db.Gonderiler.Remove(g);
            _db.SaveChanges();
            TempData["Mesaj"] = "Gönderi kaldırıldı.";
        }
        return RedirectToAction(nameof(Gonderiler));
    }

    // ---------- İletişim formundan gelen mesajlar ----------
    public IActionResult Iletisim()
    {
        return View(_db.IletisimMesajlari.OrderByDescending(m => m.Tarih).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult IletisimSil(int id)
    {
        _db.IletisimMesajlari.Where(m => m.IletisimMesajiId == id).ExecuteDelete();
        TempData["Mesaj"] = "Mesaj silindi.";
        return RedirectToAction(nameof(Iletisim));
    }

    private void DosyaSil(string? webYolu)
    {
        if (string.IsNullOrEmpty(webYolu) || !webYolu.StartsWith("/uploads/")) return;
        var tamYol = Path.Combine(_env.WebRootPath, webYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        try { if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol); } catch { }
    }
}

public class AdminPano
{
    public int KullaniciSayisi, KocSayisi, SporcuSayisi, GonderiSayisi, YorumSayisi, MesajSayisi, AntrenmanSayisi, BekleyenTalep, IletisimSayisi;
    public List<(DateTime Gun, int Gonderi, int Antrenman)> Gunler { get; set; } = new();
    public List<(string Ad, int Sayi)> EnAktifler { get; set; } = new();
    public List<IletisimMesaji> SonIletisim { get; set; } = new();
}

public class AdminKullanici
{
    public SosyalKisi Kisi { get; set; } = null!;
    public string Eposta { get; set; } = "";
    public string Detay { get; set; } = "";
    public int GonderiSayisi { get; set; }
}
