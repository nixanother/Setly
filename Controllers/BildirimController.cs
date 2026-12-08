using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTApp.Data;
using PTApp.Models;
using PTApp.Yardimci;

namespace PTApp.Controllers;

[Authorize]
public class BildirimController : Controller
{
    private readonly AppDbContext _db;

    public BildirimController(AppDbContext db)
    {
        _db = db;
    }

    // /Bildirim : son bildirimler. Sayfa açılınca hepsi okundu sayılır.
    public IActionResult Index()
    {
        var benId = User.KullaniciId();
        if (benId == null) return Forbid();

        var bildirimler = _db.Bildirimler.Where(b => b.AliciId == benId)
            .OrderByDescending(b => b.Tarih).Take(50).ToList();

        var kisiler = SosyalVeri.KisileriGetir(_db, bildirimler.Where(b => b.GonderenId != null).Select(b => b.GonderenId!.Value));
        ViewBag.Kisiler = kisiler;

        // Ekranda "yeni" olarak işaretlemek için okunmamışların numaralarını sakla, sonra okundu yap
        ViewBag.Yeniler = bildirimler.Where(b => !b.Okundu).Select(b => b.BildirimId).ToHashSet();
        foreach (var b in bildirimler.Where(b => !b.Okundu)) b.Okundu = true;
        _db.SaveChanges();

        return View(bildirimler);
    }

    // Menüdeki rozet için okunmamış sayısı (sayfa yenilenmeden güncellemek için)
    public IActionResult Sayi()
    {
        var benId = User.KullaniciId();
        return Json(new { sayi = _db.Bildirimler.Count(b => b.AliciId == benId && !b.Okundu) });
    }
}
