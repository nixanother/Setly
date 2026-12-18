using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        // Giriş yapmışsa reklam sayfası yerine kişisel pano
        if (User.AdminMi()) return RedirectToAction("Index", "Admin");
        var benId = User.KullaniciId();
        if (benId != null)
        {
            var pano = PanoHazirla(benId.Value);
            if (pano != null) return View("Pano", pano);
        }

        // Giriş yapmamış ziyaretçiye sporcuların gönderileri gösterilmez
        var sonGonderiler = new List<Gonderi>();
        var idler = sonGonderiler.Select(g => g.GonderiId).ToList();
        var begeniSayilari = _db.Begeniler.Where(b => idler.Contains(b.GonderiId))
            .GroupBy(b => b.GonderiId).Select(g => new { g.Key, Sayi = g.Count() }).ToList()
            .ToDictionary(x => x.Key, x => x.Sayi);
        var yorumSayilari = _db.Yorumlar.Where(y => idler.Contains(y.GonderiId))
            .GroupBy(y => y.GonderiId).Select(g => new { g.Key, Sayi = g.Count() }).ToList()
            .ToDictionary(x => x.Key, x => x.Sayi);
        var kisiler = SosyalVeri.KisileriGetir(_db, sonGonderiler.Select(g => g.KullaniciId));

        var model = new AnasayfaModel
        {
            KocSayisi = _db.Koclar.Count(),
            SporcuSayisi = _db.Musteriler.Count(),
            GonderiSayisi = _db.Gonderiler.Count(),
            BegeniSayisi = _db.Begeniler.Count(),
            Koclar = _db.Koclar.Include(k => k.Rutinler).Include(k => k.Musteriler)
                .OrderByDescending(k => k.Musteriler.Count).Take(3).ToList(),
            SonGonderiler = sonGonderiler.Select(g => new GonderiKart
            {
                Gonderi = g,
                Yazar = kisiler.GetValueOrDefault(g.KullaniciId) ?? new SosyalKisi { KullaniciId = g.KullaniciId, Ad = "Silinmiş hesap" },
                BegeniSayisi = begeniSayilari.GetValueOrDefault(g.GonderiId),
                YorumSayisi = yorumSayilari.GetValueOrDefault(g.GonderiId)
            }).ToList()
        };

        return View(model);
    }

    private PanoModel? PanoHazirla(int benId)
    {
        var ben = SosyalVeri.KisileriGetir(_db, new[] { benId }).GetValueOrDefault(benId);
        if (ben == null) return null;

        var simdi = Zaman.TurkiyeSimdi();
        var model = new PanoModel
        {
            Ben = ben,
            Selam = Zaman.Selam(simdi),
            Tarih = simdi.ToString("d MMMM", new System.Globalization.CultureInfo("tr-TR")) + ", " + Zaman.GunAdi(simdi),
            Takipci = _db.Takipler.Count(t => t.TakipEdilenId == benId),
            Takip = _db.Takipler.Count(t => t.TakipEdenId == benId),
            GonderiSayim = _db.Gonderiler.Count(g => g.KullaniciId == benId),
            Onerilenler = SosyalVeri.OnerilenKisiler(_db, benId, 3)
        };

        // Akıştan: takip ettiklerimin son gönderileri (yoksa herkesinki)
        var kimler = _db.Takipler.Where(t => t.TakipEdenId == benId).Select(t => t.TakipEdilenId).ToList();
        var akis = _db.Gonderiler.Where(g => kimler.Contains(g.KullaniciId)).OrderByDescending(g => g.Tarih).Take(3).ToList();
        if (akis.Count == 0)
            akis = _db.Gonderiler.Where(g => g.KullaniciId != benId).OrderByDescending(g => g.Tarih).Take(3).ToList();
        var akisIdler = akis.Select(g => g.GonderiId).ToList();
        var begeniler = _db.Begeniler.Where(b => akisIdler.Contains(b.GonderiId)).Select(b => b.GonderiId).ToList();
        var yorumlar = _db.Yorumlar.Where(y => akisIdler.Contains(y.GonderiId)).Select(y => y.GonderiId).ToList();
        var yazarlar = SosyalVeri.KisileriGetir(_db, akis.Select(g => g.KullaniciId));
        model.Akistan = akis.Select(g => new GonderiKart
        {
            Gonderi = g,
            Yazar = yazarlar.GetValueOrDefault(g.KullaniciId) ?? new SosyalKisi { KullaniciId = g.KullaniciId, Ad = "Silinmiş hesap" },
            BegeniSayisi = begeniler.Count(x => x == g.GonderiId),
            YorumSayisi = yorumlar.Count(x => x == g.GonderiId)
        }).ToList();

        if (ben.KocMu && ben.KocId != null)
        {
            model.Koc = _db.Koclar.Include(k => k.Rutinler).Include(k => k.Musteriler).FirstOrDefault(k => k.KocId == ben.KocId);
            model.GelenTalepler = _db.KoclukTalepleri.Include(t => t.Musteri)
                .Where(t => t.KocId == ben.KocId && t.Durum == "Beklemede").OrderBy(t => t.Tarih).ToList();

            var sporcuIdler = model.Koc?.Musteriler.Select(m => m.MusteriId).ToList() ?? new List<int>();
            var kayitlar = _db.Ilerlemeler.Where(i => sporcuIdler.Contains(i.MusteriId)).ToList();
            var hareketler = _db.Programlar.Where(p => sporcuIdler.Contains(p.MusteriId)).Select(p => p.MusteriId).ToList();
            var antrenmanTarihleri = _db.AntrenmanKayitlari.Where(x => sporcuIdler.Contains(x.MusteriId))
                .Select(x => new { x.MusteriId, x.Tarih }).ToList();
            model.Sporcularim = (model.Koc?.Musteriler ?? new List<Musteri>()).Select(m =>
            {
                var kendi = kayitlar.Where(i => i.MusteriId == m.MusteriId).OrderBy(i => i.Tarih).ToList();
                return new SporcuOzet
                {
                    Musteri = m,
                    SonKayit = kendi.LastOrDefault(),
                    Degisim = kendi.Count >= 2 ? Math.Round(kendi.Last().Kilo - kendi.First().Kilo, 1) : null,
                    HareketSayisi = hareketler.Count(x => x == m.MusteriId),
                    Seri = SeriHesap.Hesapla(antrenmanTarihleri.Where(x => x.MusteriId == m.MusteriId).Select(x => x.Tarih), DateTime.Now),
                    BuHaftaGun = SeriHesap.Hafta(antrenmanTarihleri.Where(x => x.MusteriId == m.MusteriId).Select(x => x.Tarih), DateTime.Now).Count(h => h.Yapildi)
                };
            }).OrderByDescending(o => o.SonKayit?.Tarih ?? DateTime.MinValue).ToList();
        }
        else if (ben.MusteriId != null)
        {
            model.Musteri = _db.Musteriler.Include(m => m.Programlar).FirstOrDefault(m => m.MusteriId == ben.MusteriId);
            if (model.Musteri?.SecilenKocId != null)
                model.Kocum = _db.Koclar.Find(model.Musteri.SecilenKocId);
            model.BekleyenTalep = _db.KoclukTalepleri.Include(t => t.Koc)
                .FirstOrDefault(t => t.MusteriId == ben.MusteriId && t.Durum == "Beklemede");

            var program = model.Musteri?.Programlar.OrderBy(p => p.ProgramId).ToList() ?? new List<AtananProgram>();
            model.ToplamHareket = program.Count;

            // Programda bugünün gününe ait hareketler varsa onları göster ("Pzt · ..." gibi)
            var onEkler = Zaman.GunOnEkleri(simdi);
            var bugun = program.Where(p => onEkler.Any(o => p.HareketAdi.StartsWith(o + " ", StringComparison.OrdinalIgnoreCase))).ToList();
            var tumOnEkler = Enum.GetValues<DayOfWeek>().SelectMany(g => Zaman.GunOnEkleri(simdi.AddDays(((int)g - (int)simdi.DayOfWeek + 7) % 7))).ToList();
            var gunlukProgramVar = program.Any(p => tumOnEkler.Any(o => p.HareketAdi.StartsWith(o + " ", StringComparison.OrdinalIgnoreCase)));
            if (bugun.Count > 0)
            {
                model.BugununProgrami = bugun;
                model.ProgramBaslik = $"{Zaman.GunAdi(simdi)} antrenmanı";
            }
            else if (gunlukProgramVar)
            {
                model.BugununProgrami = new List<AtananProgram>();
                model.ProgramBaslik = "Bugün dinlenme günü 😴";
            }
            else
            {
                model.BugununProgrami = program.Take(8).ToList();
                model.ProgramBaslik = "Programın";
            }

            model.SonKilolar = _db.Ilerlemeler.Where(i => i.MusteriId == ben.MusteriId)
                .OrderByDescending(i => i.Tarih).Take(10).ToList()
                .OrderBy(i => i.Tarih).ToList();

            // Antrenman geçmişi, seri ve bu hafta
            var antrenmanlar = _db.AntrenmanKayitlari.Where(x => x.MusteriId == ben.MusteriId)
                .OrderByDescending(x => x.Tarih).Take(60).ToList();
            var tarihler = antrenmanlar.Select(x => x.Tarih).ToList();
            model.Seri = SeriHesap.Hesapla(tarihler, DateTime.Now);
            model.Hafta = SeriHesap.Hafta(tarihler, DateTime.Now);
            model.BuHaftaGun = model.Hafta.Count(h => h.Yapildi);
            model.BugunkuKayit = antrenmanlar.FirstOrDefault(x => x.Tarih.Date == DateTime.Today);
            model.SonAntrenmanlar = antrenmanlar.Take(5).ToList();
        }

        return model;
    }

    // ---------- Hakkımızda ----------

    [Route("hakkimizda")]
    public IActionResult Hakkimizda()
    {
        ViewBag.KocSayisi = _db.Koclar.Count();
        ViewBag.SporcuSayisi = _db.Musteriler.Count();
        ViewBag.RutinSayisi = _db.Rutinler.Count();
        return View();
    }

    // ---------- İletişim ----------

    public static readonly string[] IletisimKonulari = { "Genel soru", "Koç olmak istiyorum", "Hata bildirimi", "Öneri", "Hesabımla ilgili" };

    [Route("iletisim")]
    public IActionResult Iletisim()
    {
        // Giriş yapmışsa ad ve e-posta otomatik dolsun
        if (User.KullaniciId() is int id && _db.Kullanicilar.Find(id) is Kullanici k)
        {
            ViewBag.AdSoyad = User.Identity?.Name;
            ViewBag.Eposta = k.Eposta;
        }
        return View();
    }

    [HttpPost]
    [Route("iletisim")]
    [ValidateAntiForgeryToken]
    public IActionResult Iletisim(string? adSoyad, string? eposta, string? konu, string? mesaj, string? web)
    {
        // "web" alanı sayfada gizli; doldurulmuşsa gönderen bir bottur, sessizce yok say
        if (!string.IsNullOrEmpty(web))
        {
            TempData["Mesaj"] = "Mesajın bize ulaştı, teşekkürler!";
            return RedirectToAction(nameof(Iletisim));
        }

        adSoyad = adSoyad?.Trim() ?? "";
        eposta = eposta?.Trim().ToLower() ?? "";
        mesaj = mesaj?.Trim() ?? "";
        if (!IletisimKonulari.Contains(konu)) konu = IletisimKonulari[0];

        string? hata = null;
        if (adSoyad.Length < 2 || adSoyad.Length > 60) hata = "Adını yaz (2-60 karakter).";
        else if (!eposta.Contains('@') || eposta.Length > 100) hata = "Geçerli bir e-posta adresi yaz.";
        else if (mesaj.Length < 10) hata = "Mesajın en az 10 karakter olmalı.";
        else if (mesaj.Length > 2000) hata = "Mesajın en fazla 2000 karakter olabilir.";

        if (hata != null)
        {
            ViewBag.Hata = hata;
            ViewBag.AdSoyad = adSoyad; ViewBag.Eposta = eposta; ViewBag.Konu = konu; ViewBag.MesajMetni = mesaj;
            return View();
        }

        _db.IletisimMesajlari.Add(new IletisimMesaji
        {
            AdSoyad = adSoyad, Eposta = eposta, Konu = konu!, Mesaj = mesaj,
            Tarih = DateTime.Now, KullaniciId = User.KullaniciId()
        });
        _db.SaveChanges();

        TempData["Mesaj"] = "Mesajın bize ulaştı, teşekkürler! 💜";
        return RedirectToAction(nameof(Iletisim));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
