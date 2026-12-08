using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

// Sosyal kısım: akış, paylaşım, beğeni, yorum, takip ve profil sayfası
// Akış, arama ve profiller sadece giriş yapmış kullanıcılara açık
[Authorize]
public class SosyalController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public static readonly string[] Etiketler = { "Antrenman", "Rutin", "İlerleme", "Beslenme", "Motivasyon" };
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksBoyut = 5 * 1024 * 1024; // 5 MB

    public SosyalController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // ---------- Akış ----------

    // /Sosyal?sekme=kesfet  -> herkesin gönderileri
    // /Sosyal?sekme=takip   -> sadece takip ettiklerim (ve benim)
    public IActionResult Index(string sekme = "kesfet", string? etiket = null)
    {
        var benId = User.KullaniciId();
        IQueryable<Gonderi> sorgu = _db.Gonderiler;

        if (sekme == "takip" && benId != null)
        {
            var kimler = _db.Takipler.Where(t => t.TakipEdenId == benId).Select(t => t.TakipEdilenId).ToList();
            kimler.Add(benId.Value);
            sorgu = sorgu.Where(g => kimler.Contains(g.KullaniciId));
        }
        else
        {
            sekme = "kesfet";
        }

        if (!string.IsNullOrEmpty(etiket) && Etiketler.Contains(etiket))
            sorgu = sorgu.Where(g => g.Etiket == etiket);
        else
            etiket = null;

        var gonderiler = sorgu.OrderByDescending(g => g.Tarih).Take(50).ToList();

        ViewBag.Sekme = sekme;
        ViewBag.SeciliEtiket = etiket;
        ViewBag.Etiketler = Etiketler;
        ViewBag.Onerilenler = OnerilenKisiler(benId);

        if (benId != null)
        {
            ViewBag.Ben = KisileriGetir(new[] { benId.Value }).GetValueOrDefault(benId.Value);
            ViewBag.BenimTakipci = _db.Takipler.Count(t => t.TakipEdilenId == benId);
            ViewBag.BenimTakip = _db.Takipler.Count(t => t.TakipEdenId == benId);
            ViewBag.BenimGonderi = _db.Gonderiler.Count(g => g.KullaniciId == benId);
        }

        return View(KartlariHazirla(gonderiler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Paylas(string? metin, string? etiket, IFormFile? gorsel)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();

        metin = metin?.Trim() ?? "";
        if (metin.Length == 0 && (gorsel == null || gorsel.Length == 0))
        {
            TempData["Hata"] = "Boş gönderi paylaşılamaz. Bir şeyler yaz ya da fotoğraf ekle.";
            return RedirectToAction(nameof(Index));
        }
        if (metin.Length > 1000)
        {
            TempData["Hata"] = "Gönderi en fazla 1000 karakter olabilir.";
            return RedirectToAction(nameof(Index));
        }

        string? yol = null;
        if (gorsel != null && gorsel.Length > 0)
        {
            var hata = DosyaKontrol(gorsel);
            if (hata != null)
            {
                TempData["Hata"] = hata;
                return RedirectToAction(nameof(Index));
            }
            yol = await DosyaKaydet(gorsel, "gonderiler");
        }

        _db.Gonderiler.Add(new Gonderi
        {
            KullaniciId = benId.Value,
            Metin = metin,
            GorselYolu = yol,
            Etiket = Etiketler.Contains(etiket) ? etiket! : "Antrenman",
            Tarih = DateTime.Now
        });
        _db.SaveChanges();

        TempData["Mesaj"] = "Gönderin paylaşıldı 🎉";
        return RedirectToAction(nameof(Index));
    }

    // Gönderinin yazısını, etiketini düzenle; istenirse fotoğrafı kaldır
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult GonderiDuzenle(int id, string? metin, string? etiket, bool fotoKaldir, string? donus)
    {
        var gonderi = _db.Gonderiler.Find(id);
        if (gonderi == null) return NotFound();
        if (gonderi.KullaniciId != User.KullaniciId()) return Forbid();

        metin = metin?.Trim() ?? "";
        var fotoKalacak = !fotoKaldir && !string.IsNullOrEmpty(gonderi.GorselYolu);
        if (metin.Length == 0 && !fotoKalacak)
        {
            TempData["Hata"] = "Gönderi boş kalamaz.";
            return Geri(donus, id);
        }
        if (metin.Length > 1000) metin = metin[..1000];

        gonderi.Metin = metin;
        if (Etiketler.Contains(etiket)) gonderi.Etiket = etiket!;
        if (fotoKaldir && gonderi.GorselYolu != null)
        {
            DosyaSil(gonderi.GorselYolu);
            gonderi.GorselYolu = null;
        }
        gonderi.DuzenlenmeTarihi = DateTime.Now;
        _db.SaveChanges();

        TempData["Mesaj"] = "Gönderin güncellendi.";
        return Geri(donus, id);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult GonderiSil(int id, string? donus)
    {
        var gonderi = _db.Gonderiler.Find(id);
        if (gonderi == null) return NotFound();
        if (gonderi.KullaniciId != User.KullaniciId()) return Forbid();

        _db.Begeniler.RemoveRange(_db.Begeniler.Where(b => b.GonderiId == id));
        _db.Yorumlar.RemoveRange(_db.Yorumlar.Where(y => y.GonderiId == id));
        _db.Gonderiler.Remove(gonderi);
        _db.SaveChanges();
        DosyaSil(gonderi.GorselYolu);

        TempData["Mesaj"] = "Gönderi silindi.";
        return Geri(donus, null);
    }

    // ---------- Beğeni (tekrar basınca geri alınır) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult Begen(int id, string? donus)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();
        var gonderi = _db.Gonderiler.Find(id);
        if (gonderi == null) return NotFound();

        var mevcut = _db.Begeniler.FirstOrDefault(b => b.GonderiId == id && b.KullaniciId == benId);
        bool begendim;
        if (mevcut == null)
        {
            _db.Begeniler.Add(new Begeni { GonderiId = id, KullaniciId = benId.Value, Tarih = DateTime.Now });
            Bildirimci.Ekle(_db, gonderi.KullaniciId, benId, "Begeni", "gönderini beğendi",
                GonderiLinki(gonderi), gonderi.Metin);
            begendim = true;
        }
        else
        {
            _db.Begeniler.Remove(mevcut);
            begendim = false;
        }
        _db.SaveChanges();

        if (AjaxMi())
            return Json(new { begendim, sayi = _db.Begeniler.Count(b => b.GonderiId == id) });
        return Geri(donus, id);
    }

    // ---------- Yorum ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult YorumYap(int id, string? metin, string? donus)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();
        var gonderi = _db.Gonderiler.Find(id);
        if (gonderi == null) return NotFound();

        metin = metin?.Trim() ?? "";
        if (metin.Length == 0) return Geri(donus, id);
        if (metin.Length > 500) metin = metin[..500];

        _db.Yorumlar.Add(new Yorum { GonderiId = id, KullaniciId = benId.Value, Metin = metin, Tarih = DateTime.Now });
        Bildirimci.Ekle(_db, gonderi.KullaniciId, benId, "Yorum", "gönderine yorum yaptı", GonderiLinki(gonderi), metin);
        _db.SaveChanges();
        return Geri(donus, id);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult YorumSil(int id, string? donus)
    {
        var yorum = _db.Yorumlar.Find(id);
        if (yorum == null) return NotFound();

        var benId = User.KullaniciId();
        var gonderiSahibi = _db.Gonderiler.Where(g => g.GonderiId == yorum.GonderiId).Select(g => g.KullaniciId).FirstOrDefault();
        // Yorumu yazan ya da gönderinin sahibi silebilir
        if (yorum.KullaniciId != benId && gonderiSahibi != benId) return Forbid();

        _db.Yorumlar.Remove(yorum);
        _db.SaveChanges();
        return Geri(donus, yorum.GonderiId);
    }

    // ---------- Takip (tekrar basınca takipten çıkar) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public IActionResult TakipEt(int id, string? donus)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();
        if (id == benId) return BadRequest();
        if (!_db.Kullanicilar.Any(k => k.KullaniciId == id)) return NotFound();

        var mevcut = _db.Takipler.FirstOrDefault(t => t.TakipEdenId == benId && t.TakipEdilenId == id);
        bool takipEdiyorum;
        if (mevcut == null)
        {
            _db.Takipler.Add(new Takip { TakipEdenId = benId.Value, TakipEdilenId = id, Tarih = DateTime.Now });
            Bildirimci.Ekle(_db, id, benId, "Takip", "seni takip etmeye başladı", Url.Action(nameof(Profil), new { id = benId }));
            takipEdiyorum = true;
        }
        else
        {
            _db.Takipler.Remove(mevcut);
            takipEdiyorum = false;
        }
        _db.SaveChanges();

        if (AjaxMi())
            return Json(new { takipEdiyorum, takipci = _db.Takipler.Count(t => t.TakipEdilenId == id) });
        return Geri(donus, null);
    }

    // ---------- Arama ----------

    // /Sosyal/Ara?q=ahmet  -> kişiler (koç + sporcu) ve gönderiler
    public IActionResult Ara(string? q)
    {
        q = q?.Trim() ?? "";
        ViewBag.Sorgu = q;
        ViewBag.Etiketler = Etiketler;
        if (q.Length < 2)
        {
            ViewBag.Kisiler = new List<SosyalKisi>();
            ViewBag.Onerilenler = OnerilenKisiler(User.KullaniciId());
            return View(new List<GonderiKart>());
        }

        var tr = new System.Globalization.CultureInfo("tr-TR");
        bool Eslesir(string? metin) => metin != null && tr.CompareInfo.IndexOf(metin, q, System.Globalization.CompareOptions.IgnoreCase) >= 0;

        // Veri az olduğu için bellekte arıyoruz (Türkçe büyük/küçük harf duyarsız)
        var kocIdler = _db.Koclar.ToList()
            .Where(k => Eslesir(k.AdSoyad) || Eslesir(k.Uzmanlik) || Eslesir(k.Unvan))
            .Select(k => k.KocId).ToList();
        var musteriIdler = _db.Musteriler.ToList()
            .Where(m => Eslesir(m.AdSoyad))
            .Select(m => m.MusteriId).ToList();
        var hesapIdler = _db.Kullanicilar
            .Where(k => (k.KocId != null && kocIdler.Contains(k.KocId.Value)) || (k.MusteriId != null && musteriIdler.Contains(k.MusteriId.Value)))
            .Select(k => k.KullaniciId).ToList();
        var kisiler = KisileriGetir(hesapIdler).Values.OrderByDescending(k => k.KocMu).ThenBy(k => k.Ad).ToList();

        var gonderiler = _db.Gonderiler.OrderByDescending(g => g.Tarih).Take(300).ToList()
            .Where(g => Eslesir(g.Metin) || Eslesir(g.Etiket)).Take(20).ToList();

        // Takip durumları (butonlar doğru görünsün)
        var benId = User.KullaniciId();
        ViewBag.TakipEttiklerim = benId == null ? new HashSet<int>()
            : _db.Takipler.Where(t => t.TakipEdenId == benId).Select(t => t.TakipEdilenId).ToHashSet();
        ViewBag.Kisiler = kisiler;
        return View(KartlariHazirla(gonderiler));
    }

    // ---------- Profil ----------

    // /Sosyal/Profil/5  (5 = KullaniciId)
    public IActionResult Profil(int id)
    {
        var kisi = KisileriGetir(new[] { id }).GetValueOrDefault(id);
        if (kisi == null) return NotFound();

        var benId = User.KullaniciId();
        var gonderiler = _db.Gonderiler.Where(g => g.KullaniciId == id).OrderByDescending(g => g.Tarih).ToList();
        var gonderiIdler = gonderiler.Select(g => g.GonderiId).ToList();

        var model = new ProfilSayfasi
        {
            Kisi = kisi,
            TakipciSayisi = _db.Takipler.Count(t => t.TakipEdilenId == id),
            TakipSayisi = _db.Takipler.Count(t => t.TakipEdenId == id),
            GonderiSayisi = gonderiler.Count,
            AlinanBegeni = _db.Begeniler.Count(b => gonderiIdler.Contains(b.GonderiId)),
            BenTakipEdiyorum = benId != null && _db.Takipler.Any(t => t.TakipEdenId == benId && t.TakipEdilenId == id),
            KendiProfilim = benId == id,
            Gonderiler = KartlariHazirla(gonderiler)
        };

        // Müşterinin ilerleme sayfasına link: gizlilik ayarına uy
        if (kisi.MusteriId != null)
        {
            var musteri = _db.Musteriler.Find(kisi.MusteriId);
            model.IlerlemeLinkiGoster = musteri != null && User.IlerlemeGorebilir(musteri);
        }

        ViewBag.Etiketler = Etiketler;
        return View(model);
    }

    // Müşteri kendi profil fotoğrafını ve biyografisini günceller (koçlar bunu Koç > Profili Düzenle'den yapar)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Musteri")]
    public async Task<IActionResult> ProfilGuncelle(string? adSoyad, string? biyografi, IFormFile? foto, bool fotoKaldir = false)
    {
        var musteri = _db.Musteriler.Find(User.MusteriId());
        if (musteri == null) return NotFound();

        adSoyad = adSoyad?.Trim() ?? "";
        var isimDegisti = adSoyad.Length >= 2 && adSoyad.Length <= 60 && adSoyad != musteri.AdSoyad;
        if (isimDegisti) musteri.AdSoyad = adSoyad;

        musteri.Biyografi = (biyografi?.Trim() ?? "");
        if (musteri.Biyografi.Length > 300) musteri.Biyografi = musteri.Biyografi[..300];

        if (foto != null && foto.Length > 0)
        {
            var hata = DosyaKontrol(foto);
            if (hata != null)
            {
                TempData["Hata"] = hata;
                return RedirectToAction(nameof(Profil), new { id = User.KullaniciId() });
            }
            DosyaSil(musteri.ProfilFoto);
            musteri.ProfilFoto = await DosyaKaydet(foto, "profiller");
        }
        else if (fotoKaldir)
        {
            DosyaSil(musteri.ProfilFoto);
            musteri.ProfilFoto = null;
        }

        _db.SaveChanges();
        if (isimDegisti) await Oturum.YenileAsync(HttpContext, _db); // menüdeki isim de değişsin
        TempData["Mesaj"] = "Profilin güncellendi.";
        return RedirectToAction(nameof(Profil), new { id = User.KullaniciId() });
    }

    // ---------- Yardımcı metotlar ----------

    // Kullanıcı numaralarından ad, fotoğraf, rol bilgisi (ortak metot: Yardimci/SosyalVeri.cs)
    private Dictionary<int, SosyalKisi> KisileriGetir(IEnumerable<int> kullaniciIdler)
        => SosyalVeri.KisileriGetir(_db, kullaniciIdler);

    // Gönderilere beğeni sayısı, "ben beğendim mi", yorumlar ve yazar bilgisini ekler
    private List<GonderiKart> KartlariHazirla(List<Gonderi> gonderiler)
    {
        var idler = gonderiler.Select(g => g.GonderiId).ToList();
        var begeniler = _db.Begeniler.Where(b => idler.Contains(b.GonderiId)).ToList();
        var yorumlar = _db.Yorumlar.Where(y => idler.Contains(y.GonderiId)).OrderBy(y => y.Tarih).ToList();

        var kisiler = KisileriGetir(gonderiler.Select(g => g.KullaniciId).Concat(yorumlar.Select(y => y.KullaniciId)));
        var benId = User.KullaniciId();

        SosyalKisi Kisi(int id) => kisiler.GetValueOrDefault(id) ?? new SosyalKisi { KullaniciId = id, Ad = "Silinmiş hesap" };

        return gonderiler.Select(g => new GonderiKart
        {
            Gonderi = g,
            Yazar = Kisi(g.KullaniciId),
            BegeniSayisi = begeniler.Count(b => b.GonderiId == g.GonderiId),
            BenBegendim = benId != null && begeniler.Any(b => b.GonderiId == g.GonderiId && b.KullaniciId == benId),
            Yorumlar = yorumlar.Where(y => y.GonderiId == g.GonderiId)
                               .Select(y => new YorumKart { Yorum = y, Yazar = Kisi(y.KullaniciId) })
                               .ToList()
        }).ToList();
    }

    private List<SosyalKisi> OnerilenKisiler(int? benId) => SosyalVeri.OnerilenKisiler(_db, benId);

    private string GonderiLinki(Gonderi g) => Url.Action(nameof(Profil), new { id = g.KullaniciId }) + "#g" + g.GonderiId;

    private bool AjaxMi() => Request.Headers["X-Requested-With"] == "fetch";

    // İşlemden sonra kullanıcıyı geldiği sayfaya (ve ilgili gönderiye) geri gönderir
    private IActionResult Geri(string? donus, int? gonderiId)
    {
        var hedef = !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus) ? donus : Url.Action(nameof(Index))!;
        if (gonderiId != null) hedef += "#g" + gonderiId;
        return Redirect(hedef);
    }

    private static string? DosyaKontrol(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return "Sadece JPG, PNG veya WEBP yükleyebilirsin.";
        if (dosya.Length > MaksBoyut)
            return "Dosya en fazla 5 MB olabilir.";
        return null;
    }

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
