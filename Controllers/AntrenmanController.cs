using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

// Sporcunun tamamladığı antrenmanları kaydeder
[Authorize(Roles = "Musteri")]
public class AntrenmanController : Controller
{
    private readonly AppDbContext _db;

    public AntrenmanController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bitir(string? baslik, int[]? yapilanlar, int toplam, int? sure, string? not, bool paylas)
    {
        var musteriId = User.MusteriId();
        if (musteriId == null) return Forbid();

        // Sadece bu müşterinin programındaki hareketler sayılır
        var program = _db.Programlar.Where(p => p.MusteriId == musteriId).ToList();
        var secilenler = program.Where(p => (yapilanlar ?? Array.Empty<int>()).Contains(p.ProgramId)).ToList();
        if (secilenler.Count == 0)
        {
            TempData["Hata"] = "Kaydetmek için en az bir hareketi işaretle.";
            return RedirectToAction("Index", "Home");
        }

        var simdi = DateTime.Now;
        var kayit = new AntrenmanKaydi
        {
            MusteriId = musteriId.Value,
            Tarih = simdi,
            Baslik = string.IsNullOrWhiteSpace(baslik) ? "Antrenman" : baslik.Trim(),
            Hareketler = string.Join("\n", secilenler.Select(p => HareketAdi(p.HareketAdi) + " · " + p.SetTekrar)),
            TamamlananHareket = secilenler.Count,
            ToplamHareket = Math.Max(toplam, secilenler.Count),
            SureDakika = sure is > 0 and < 600 ? sure : null,
            Not = not?.Trim() ?? ""
        };
        _db.AntrenmanKayitlari.Add(kayit);
        _db.SaveChanges();

        var seri = SeriHesap.Hesapla(_db.AntrenmanKayitlari.Where(a => a.MusteriId == musteriId).Select(a => a.Tarih).ToList(), simdi);

        // Koçuna haber ver
        var musteri = _db.Musteriler.Find(musteriId);
        var benId = User.KullaniciId();
        if (musteri?.SecilenKocId != null)
        {
            var kocHesap = Bildirimci.KocHesabi(_db, musteri.SecilenKocId.Value);
            if (kocHesap != null)
                Bildirimci.Ekle(_db, kocHesap.Value, benId, "Antrenman",
                    $"antrenmanını tamamladı ({kayit.TamamlananHareket}/{kayit.ToplamHareket} hareket)",
                    Url.Action("Detay", "Musteriler", new { id = musteriId }), kayit.Baslik);
        }

        // İstenirse akışta paylaş
        if (paylas && benId != null)
        {
            var metin = $"✅ {kayit.Baslik} tamamlandı! {kayit.TamamlananHareket}/{kayit.ToplamHareket} hareket";
            if (kayit.SureDakika != null) metin += $" · ⏱ {kayit.SureDakika} dk";
            if (seri >= 2) metin += $" · 🔥 {seri} günlük seri";
            if (!string.IsNullOrWhiteSpace(kayit.Not)) metin += "\n" + kayit.Not;
            _db.Gonderiler.Add(new Gonderi { KullaniciId = benId.Value, Metin = metin, Etiket = "Antrenman", Tarih = simdi });
        }
        _db.SaveChanges();

        TempData["Mesaj"] = seri >= 2
            ? $"Antrenman kaydedildi! 🔥 {seri} gündür üst üste antrenman yapıyorsun."
            : "Antrenman kaydedildi! 💪 Yarın da gel, seriyi başlat.";
        return RedirectToAction("Index", "Home");
    }

    // "Pzt · Leg Press" -> "Leg Press"
    private static string HareketAdi(string ad) => ad.Contains(" · ") ? ad[(ad.IndexOf(" · ") + 3)..] : ad;
}
