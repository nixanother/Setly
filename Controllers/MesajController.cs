using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

// Koç ile sporcusu arasında birebir mesajlaşma
[Authorize]
public class MesajController : Controller
{
    private readonly AppDbContext _db;
    public const int MaxUzunluk = 1000;

    public MesajController(AppDbContext db)
    {
        _db = db;
    }

    // /Mesaj        -> sohbet listesi
    // /Mesaj/Index/5 -> 5 numaralı hesapla olan sohbet açık
    public IActionResult Index(int? id)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();

        // Muhataplar: şu an mesajlaşabildiklerim + daha önce yazıştıklarım (koç değişmiş olabilir)
        var izinli = MesajVeri.Muhataplar(_db, User);
        var eskiler = _db.Mesajlar.Where(m => m.GonderenId == benId || m.AliciId == benId)
            .Select(m => m.GonderenId == benId ? m.AliciId : m.GonderenId).Distinct().ToList();
        var hepsi = izinli.Union(eskiler).ToList();

        var kisiler = SosyalVeri.KisileriGetir(_db, hepsi);
        var sonMesajlar = _db.Mesajlar.Where(m => m.GonderenId == benId || m.AliciId == benId)
            .OrderByDescending(m => m.Tarih).ToList()
            .GroupBy(m => m.GonderenId == benId ? m.AliciId : m.GonderenId)
            .ToDictionary(g => g.Key, g => g.First());
        var okunmamislar = _db.Mesajlar.Where(m => m.AliciId == benId && !m.Okundu)
            .GroupBy(m => m.GonderenId).Select(g => new { g.Key, Sayi = g.Count() })
            .ToDictionary(x => x.Key, x => x.Sayi);

        var sohbetler = hepsi.Where(kisiler.ContainsKey).Select(k => new SohbetOzet
        {
            Kisi = kisiler[k],
            SonMesaj = sonMesajlar.GetValueOrDefault(k),
            Okunmamis = okunmamislar.GetValueOrDefault(k),
            YazabilirMi = izinli.Contains(k)
        })
        .OrderByDescending(s => s.SonMesaj?.Tarih ?? DateTime.MinValue)
        .ThenBy(s => s.Kisi.Ad)
        .ToList();

        var model = new MesajSayfasi { Sohbetler = sohbetler, BenId = benId.Value };

        if (id != null)
        {
            var secili = sohbetler.FirstOrDefault(s => s.Kisi.KullaniciId == id);
            if (secili == null) return RedirectToAction(nameof(Index)); // başkasının sohbetini açamaz
            model.Secili = secili;
            model.Mesajlar = SohbetMesajlari(benId.Value, id.Value).ToList();

            // Açılan sohbetteki gelen mesajlar okundu
            var okunacak = _db.Mesajlar.Where(m => m.GonderenId == id && m.AliciId == benId && !m.Okundu).ToList();
            foreach (var m in okunacak) m.Okundu = true;
            _db.SaveChanges();
            secili.Okunmamis = 0;
        }

        return View(model);
    }

    // Koç / sporcu numarasından sohbete git (panodaki ve müşteri sayfasındaki butonlar için)
    public IActionResult Baslat(int? musteriId, int? kocId)
    {
        int? hesap = musteriId != null ? Bildirimci.MusteriHesabi(_db, musteriId.Value)
                   : kocId != null ? Bildirimci.KocHesabi(_db, kocId.Value) : null;
        if (hesap == null || !MesajVeri.IzinliMi(_db, User, hesap.Value))
        {
            TempData["Hata"] = "Sadece koçunla ya da kendi sporcularınla mesajlaşabilirsin.";
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Index), new { id = hesap });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Gonder(int aliciId, string? metin)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();
        metin = metin?.Trim() ?? "";

        string? hata = null;
        if (metin.Length == 0) hata = "Boş mesaj gönderilemez.";
        else if (metin.Length > MaxUzunluk) hata = $"Mesaj en fazla {MaxUzunluk} karakter olabilir.";
        else if (!MesajVeri.IzinliMi(_db, User, aliciId)) hata = "Bu kişiye mesaj gönderemezsin.";

        var ajax = Request.Headers["X-Requested-With"] == "fetch";
        if (hata != null)
        {
            if (ajax) return BadRequest(new { hata });
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index), new { id = aliciId });
        }

        var mesaj = new Mesaj { GonderenId = benId.Value, AliciId = aliciId, Metin = metin, Tarih = DateTime.Now };
        _db.Mesajlar.Add(mesaj);
        _db.SaveChanges();

        if (ajax) return Json(Json_(mesaj, benId.Value));
        return RedirectToAction(nameof(Index), new { id = aliciId });
    }

    // Sayfa açıkken 3 saniyede bir yeni mesajları çeker (sayfa yenilenmeden)
    public IActionResult Yeni(int id, int sonId)
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();

        var yeniler = SohbetMesajlari(benId.Value, id).Where(m => m.MesajId > sonId).ToList();
        var okunacak = yeniler.Where(m => m.AliciId == benId && !m.Okundu).ToList();
        if (okunacak.Count > 0)
        {
            foreach (var m in okunacak) m.Okundu = true;
            _db.SaveChanges();
        }
        // Karşı taraf benim mesajlarımı okudu mu? (✓✓ için)
        var okunanSon = _db.Mesajlar.Where(m => m.GonderenId == benId && m.AliciId == id && m.Okundu)
            .Select(m => (int?)m.MesajId).Max() ?? 0;

        return Json(new { mesajlar = yeniler.Select(m => Json_(m, benId.Value)), okunanSon });
    }

    // Menüdeki rozet
    public IActionResult Sayi() => Json(new { sayi = MesajVeri.Okunmamis(_db, User.KullaniciId()) });

    private IQueryable<Mesaj> SohbetMesajlari(int benId, int digerId) =>
        _db.Mesajlar.Where(m => (m.GonderenId == benId && m.AliciId == digerId) || (m.GonderenId == digerId && m.AliciId == benId))
            .OrderBy(m => m.MesajId);

    private static object Json_(Mesaj m, int benId) => new
    {
        id = m.MesajId,
        metin = m.Metin,
        saat = m.Tarih.ToString("HH:mm"),
        gun = m.Tarih.ToString("dd.MM.yyyy"),
        benim = m.GonderenId == benId,
        okundu = m.Okundu
    };
}

public class SohbetOzet
{
    public SosyalKisi Kisi { get; set; } = null!;
    public Mesaj? SonMesaj { get; set; }
    public int Okunmamis { get; set; }
    public bool YazabilirMi { get; set; }
}

public class MesajSayfasi
{
    public int BenId { get; set; }
    public List<SohbetOzet> Sohbetler { get; set; } = new();
    public SohbetOzet? Secili { get; set; }
    public List<Mesaj> Mesajlar { get; set; } = new();
}
