using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

public class KoclarController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksBoyut = 5 * 1024 * 1024; // 5 MB

    public KoclarController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // /Koclar : tüm koçların listesi (herkes görebilir)
    public IActionResult Index(string? q, string? uzmanlik)
    {
        var tumu = _db.Koclar
            .Include(k => k.Rutinler)
            .Include(k => k.Musteriler)
            .ToList();

        // Filtre çipleri için uzmanlık alanları
        ViewBag.Uzmanliklar = tumu.Select(k => k.Uzmanlik).Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct().OrderBy(u => u).ToList();
        ViewBag.Sorgu = q;
        ViewBag.SeciliUzmanlik = uzmanlik;

        // Türkçe büyük/küçük harf duyarsız arama
        var tr = new System.Globalization.CultureInfo("tr-TR");
        bool Icerir(string? metin, string aranan) => metin != null && tr.CompareInfo.IndexOf(metin, aranan, System.Globalization.CompareOptions.IgnoreCase) >= 0;

        var koclar = tumu.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q))
            koclar = koclar.Where(k => Icerir(k.AdSoyad, q.Trim()) || Icerir(k.Unvan, q.Trim()) || Icerir(k.Uzmanlik, q.Trim()) || Icerir(k.Tanitim, q.Trim()));
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            koclar = koclar.Where(k => k.Uzmanlik == uzmanlik);

        return View(koclar.OrderByDescending(k => k.Musteriler.Count).ToList());
    }

    // /Koclar/Detay/1 : koç profili ve rutinleri (herkes görebilir)
    public IActionResult Detay(int id)
    {
        var koc = _db.Koclar
            .Include(k => k.Rutinler)
            .Include(k => k.Musteriler)
            .FirstOrDefault(k => k.KocId == id);

        if (koc == null) return NotFound();

        ViewBag.KendiProfili = User.KocId() == id;

        // Giriş yapan müşterinin şu anki koçu ve bekleyen talebi
        var musteriId = User.MusteriId();
        if (musteriId != null)
        {
            ViewBag.SeciliKocId = _db.Musteriler.Find(musteriId)?.SecilenKocId;
            ViewBag.BekleyenTalep = _db.KoclukTalepleri
                .FirstOrDefault(t => t.MusteriId == musteriId && t.Durum == "Beklemede");
        }

        // Koç kendi profilindeyse gelen bekleyen talepler
        if (User.KocId() == id)
        {
            ViewBag.GelenTalepler = _db.KoclukTalepleri
                .Include(t => t.Musteri)
                .Where(t => t.KocId == id && t.Durum == "Beklemede")
                .OrderBy(t => t.Tarih)
                .ToList();
        }

        return View(koc);
    }

    // ---------- Koçluk talebi: müşteri başvurur, koç kabul/red eder ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Musteri")]
    public IActionResult TalepGonder(int id, string? mesaj)
    {
        var koc = _db.Koclar.Find(id);
        var musteriId = User.MusteriId();
        var musteri = musteriId == null ? null : _db.Musteriler.Find(musteriId);
        if (koc == null || musteri == null) return NotFound();

        if (musteri.SecilenKocId == id)
        {
            TempData["Mesaj"] = "Zaten bu koçla çalışıyorsun.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        // Aynı anda sadece bir bekleyen talep olabilir
        if (_db.KoclukTalepleri.Any(t => t.MusteriId == musteri.MusteriId && t.Durum == "Beklemede"))
        {
            TempData["Hata"] = "Zaten bekleyen bir koçluk talebin var. Önce onun yanıtlanmasını bekle.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        _db.KoclukTalepleri.Add(new KoclukTalebi
        {
            KocId = id,
            MusteriId = musteri.MusteriId,
            Mesaj = mesaj?.Trim() ?? "",
            Durum = "Beklemede",
            Tarih = DateTime.Now
        });
        var kocHesap = Bildirimci.KocHesabi(_db, id);
        if (kocHesap != null)
            Bildirimci.Ekle(_db, kocHesap.Value, User.KullaniciId(), "YeniTalep", "sana koçluk talebi gönderdi",
                Url.Action(nameof(Detay), new { id }), mesaj);
        _db.SaveChanges();
        TempData["Mesaj"] = $"Koçluk talebin {koc.AdSoyad} adlı koça gönderildi. Koç onaylayınca programın başlayacak.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Musteri")]
    public IActionResult TalepIptal(int id)
    {
        var talep = _db.KoclukTalepleri.Find(id);
        if (talep == null) return NotFound();
        if (talep.MusteriId != User.MusteriId() || talep.Durum != "Beklemede") return Forbid();

        var kocId = talep.KocId;
        _db.KoclukTalepleri.Remove(talep);
        _db.SaveChanges();
        TempData["Mesaj"] = "Talebin geri çekildi.";
        return RedirectToAction(nameof(Detay), new { id = kocId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Koc")]
    public IActionResult TalepYanitla(int id, bool kabul)
    {
        var talep = _db.KoclukTalepleri.Include(t => t.Musteri).FirstOrDefault(t => t.TalepId == id);
        if (talep == null) return NotFound();
        if (talep.KocId != User.KocId()) return Forbid();
        if (talep.Durum != "Beklemede") return RedirectToAction(nameof(Detay), new { id = talep.KocId });

        talep.Durum = kabul ? "Kabul" : "Red";
        talep.YanitTarihi = DateTime.Now;

        if (kabul && talep.Musteri != null)
            talep.Musteri.SecilenKocId = talep.KocId; // artık bu koçun müşterisi

        var musteriHesap = Bildirimci.MusteriHesabi(_db, talep.MusteriId);
        if (musteriHesap != null)
            Bildirimci.Ekle(_db, musteriHesap.Value, User.KullaniciId(), kabul ? "TalepKabul" : "TalepRed",
                kabul ? "koçluk talebini kabul etti 🎉" : "koçluk talebini kabul etmedi",
                kabul ? "/" : Url.Action(nameof(Index)));

        _db.SaveChanges();
        TempData["Mesaj"] = kabul
            ? $"{talep.Musteri?.AdSoyad} artık senin müşterin. Programını atayabilirsin."
            : $"{talep.Musteri?.AdSoyad} adlı müşterinin talebi reddedildi.";
        return RedirectToAction(nameof(Detay), new { id = talep.KocId });
    }

    // ---------- Profil düzenleme (sadece koçun kendisi) ----------

    [Authorize(Roles = "Koc")]
    public IActionResult Duzenle(int id)
    {
        if (User.KocId() != id) return Forbid();

        var koc = _db.Koclar.Find(id);
        if (koc == null) return NotFound();
        return View(koc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Koc")]
    public async Task<IActionResult> Duzenle(int id, string adSoyad, string unvan, string uzmanlik, string tanitim, IFormFile? foto, bool fotoKaldir = false)
    {
        if (User.KocId() != id) return Forbid();

        var koc = _db.Koclar.Find(id);
        if (koc == null) return NotFound();

        if (string.IsNullOrWhiteSpace(adSoyad))
            ModelState.AddModelError("adSoyad", "Ad soyad boş olamaz.");

        string? yeniYol = null;
        if (foto != null && foto.Length > 0)
        {
            var hata = DosyaKontrol(foto);
            if (hata != null) ModelState.AddModelError("foto", hata);
            else yeniYol = await DosyaKaydet(foto, "koclar");
        }

        if (!ModelState.IsValid) return View(koc);

        koc.AdSoyad = adSoyad.Trim();
        koc.Unvan = unvan?.Trim() ?? "";
        koc.Uzmanlik = uzmanlik?.Trim() ?? "";
        koc.Tanitim = tanitim?.Trim() ?? "";
        if (yeniYol != null)
        {
            DosyaSil(koc.ProfilFoto); // eski fotoğrafı kaldır
            koc.ProfilFoto = yeniYol;
        }
        else if (fotoKaldir)
        {
            DosyaSil(koc.ProfilFoto);
            koc.ProfilFoto = null;
        }

        _db.SaveChanges();
        await Oturum.YenileAsync(HttpContext, _db); // isim değiştiyse menüde de güncellensin
        TempData["Mesaj"] = "Profilin güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------- Rutin ekleme / silme (sadece koçun kendisi) ----------

    [Authorize(Roles = "Koc")]
    public IActionResult RutinEkle(int id)
    {
        if (User.KocId() != id) return Forbid();

        var koc = _db.Koclar.Find(id);
        if (koc == null) return NotFound();
        ViewBag.Koc = koc;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Koc")]
    public async Task<IActionResult> RutinEkle(int id, string baslik, string aciklama, IFormFile? gorsel)
    {
        if (User.KocId() != id) return Forbid();

        var koc = _db.Koclar.Find(id);
        if (koc == null) return NotFound();

        if (string.IsNullOrWhiteSpace(baslik))
            ModelState.AddModelError("baslik", "Rutin başlığı boş olamaz.");

        string? yol = null;
        if (gorsel != null && gorsel.Length > 0)
        {
            var hata = DosyaKontrol(gorsel);
            if (hata != null) ModelState.AddModelError("gorsel", hata);
            else yol = await DosyaKaydet(gorsel, "rutinler");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Koc = koc;
            return View();
        }

        _db.Rutinler.Add(new Rutin
        {
            KocId = id,
            Baslik = baslik.Trim(),
            Aciklama = aciklama?.Trim() ?? "",
            GorselYolu = yol
        });
        _db.SaveChanges();
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Koc")]
    public IActionResult RutinSil(int id)
    {
        var rutin = _db.Rutinler.Find(id);
        if (rutin == null) return NotFound();
        if (User.KocId() != rutin.KocId) return Forbid();

        var kocId = rutin.KocId;
        DosyaSil(rutin.GorselYolu);
        _db.Rutinler.Remove(rutin);
        _db.SaveChanges();
        return RedirectToAction(nameof(Detay), new { id = kocId });
    }

    // ---------- Yardımcı metotlar ----------

    private static string? DosyaKontrol(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return "Sadece JPG, PNG veya WEBP yükleyebilirsin.";
        if (dosya.Length > MaksBoyut)
            return "Dosya en fazla 5 MB olabilir.";
        return null;
    }

    // wwwroot/uploads/{klasor}/ içine benzersiz isimle kaydeder, "/uploads/..." yolunu döndürür
    private async Task<string> DosyaKaydet(IFormFile dosya, string klasor)
    {
        var hedefKlasor = Path.Combine(_env.WebRootPath, "uploads", klasor);
        Directory.CreateDirectory(hedefKlasor);

        var dosyaAdi = Guid.NewGuid().ToString("N") + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        using (var akis = new FileStream(Path.Combine(hedefKlasor, dosyaAdi), FileMode.Create))
        {
            await dosya.CopyToAsync(akis);
        }
        return $"/uploads/{klasor}/{dosyaAdi}";
    }

    private void DosyaSil(string? webYolu)
    {
        if (string.IsNullOrEmpty(webYolu) || !webYolu.StartsWith("/uploads/")) return;
        var tamYol = Path.Combine(_env.WebRootPath, webYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol);
    }
}
