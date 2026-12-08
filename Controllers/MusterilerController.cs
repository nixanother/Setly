using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

// Sporcu bilgileri sadece giriş yapmış kullanıcılara açık
[Authorize]
public class MusterilerController : Controller
{
    private readonly AppDbContext _db;

    public MusterilerController(AppDbContext db)
    {
        _db = db;
    }

    // /Musteriler : müşteri listesi (gizli olanların bilgileri View'da saklanır)
    public IActionResult Index()
    {
        var musteriler = _db.Musteriler
            .Include(m => m.SecilenKoc)
            .Include(m => m.Ilerlemeler)
            .ToList();
        return View(musteriler);
    }

    // /Musteriler/Detay/1 : atanan program ve ilerleme takibi
    public IActionResult Detay(int id)
    {
        var musteri = _db.Musteriler
            .Include(m => m.SecilenKoc)
            .Include(m => m.Programlar)
            .Include(m => m.Ilerlemeler)
            .FirstOrDefault(m => m.MusteriId == id);

        if (musteri == null) return NotFound();

        ViewBag.KendisiMi = User.MusteriId() == id;                                       // müşteri kendi sayfasında mı?
        ViewBag.KocuMu = User.KocId() != null && User.KocId() == musteri.SecilenKocId;   // bakan kişi bu müşterinin koçu mu?
        ViewBag.IlerlemeGorebilir = User.IlerlemeGorebilir(musteri);

        // Antrenman geçmişi ve seri (13. hafta)
        var antrenmanlar = _db.AntrenmanKayitlari.Where(x => x.MusteriId == id).OrderByDescending(x => x.Tarih).Take(60).ToList();
        ViewBag.Antrenmanlar = antrenmanlar.Take(10).ToList();
        ViewBag.Seri = SeriHesap.Hesapla(antrenmanlar.Select(x => x.Tarih), DateTime.Now);
        ViewBag.BuHafta = SeriHesap.Hafta(antrenmanlar.Select(x => x.Tarih), DateTime.Now).Count(h => h.Yapildi);

        // Müşteri kendi sayfasındaysa son koçluk talebinin durumu
        if (User.MusteriId() == id)
        {
            ViewBag.SonTalep = _db.KoclukTalepleri
                .Include(t => t.Koc)
                .Where(t => t.MusteriId == id)
                .OrderByDescending(t => t.Tarih)
                .FirstOrDefault();
        }
        return View(musteri);
    }

    // ---------- Gizlilik (sadece müşterinin kendisi) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Musteri")]
    public IActionResult GizlilikDegistir(int id)
    {
        if (User.MusteriId() != id) return Forbid();

        var musteri = _db.Musteriler.Find(id);
        if (musteri == null) return NotFound();

        musteri.IlerlemeGizli = !musteri.IlerlemeGizli;
        _db.SaveChanges();
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------- İlerleme kaydı (sadece müşterinin kendisi) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Musteri")]
    public IActionResult IlerlemeEkle(int id, string tarih, string kilo, string? notlar)
    {
        if (User.MusteriId() != id) return Forbid();

        // "65,4" ve "65.4" ikisini de kabul et
        if (!double.TryParse((kilo ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var kiloDegeri)
            || kiloDegeri < 20 || kiloDegeri > 300)
        {
            TempData["Hata"] = "Geçerli bir kilo gir (20-300 kg arası).";
            return RedirectToAction(nameof(Detay), new { id });
        }

        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarihDegeri))
            tarihDegeri = DateTime.Today;

        _db.Ilerlemeler.Add(new Ilerleme
        {
            MusteriId = id,
            Tarih = tarihDegeri,
            Kilo = Math.Round(kiloDegeri, 1),
            Notlar = notlar?.Trim() ?? ""
        });
        _db.SaveChanges();
        TempData["Mesaj"] = "İlerleme kaydın eklendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Musteri")]
    public IActionResult IlerlemeSil(int id)
    {
        var kayit = _db.Ilerlemeler.Find(id);
        if (kayit == null) return NotFound();
        if (User.MusteriId() != kayit.MusteriId) return Forbid();

        _db.Ilerlemeler.Remove(kayit);
        _db.SaveChanges();
        return RedirectToAction(nameof(Detay), new { id = kayit.MusteriId });
    }

    // ---------- Program atama (sadece müşterinin koçu) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Koc")]
    public IActionResult ProgramEkle(int id, string hareketAdi, string setTekrar)
    {
        var musteri = _db.Musteriler.Find(id);
        if (musteri == null) return NotFound();
        if (User.KocId() != musteri.SecilenKocId) return Forbid();

        if (string.IsNullOrWhiteSpace(hareketAdi) || string.IsNullOrWhiteSpace(setTekrar))
        {
            TempData["Hata"] = "Hareket adı ve set/tekrar boş olamaz.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        _db.Programlar.Add(new AtananProgram
        {
            KocId = User.KocId()!.Value,
            MusteriId = id,
            HareketAdi = hareketAdi.Trim(),
            SetTekrar = setTekrar.Trim()
        });
        _db.SaveChanges();
        TempData["Mesaj"] = "Hareket programa eklendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Koc")]
    public IActionResult ProgramSil(int id)
    {
        var program = _db.Programlar.Find(id);
        if (program == null) return NotFound();

        var musteri = _db.Musteriler.Find(program.MusteriId);
        if (musteri == null || User.KocId() != musteri.SecilenKocId) return Forbid();

        _db.Programlar.Remove(program);
        _db.SaveChanges();
        return RedirectToAction(nameof(Detay), new { id = program.MusteriId });
    }
}
