namespace PTApp.Yardimci;

// Antrenman serisi (streak) hesapları
public static class SeriHesap
{
    // Bugün ya da dün antrenman yapıldıysa, geriye doğru kaç gün üst üste yapılmış?
    public static int Hesapla(IEnumerable<DateTime> tarihler, DateTime bugun)
    {
        var gunler = tarihler.Select(t => t.Date).Distinct().ToHashSet();
        var gun = bugun.Date;
        if (!gunler.Contains(gun)) gun = gun.AddDays(-1);   // bugün henüz yapmadıysa seri dünden sayılır
        var seri = 0;
        while (gunler.Contains(gun)) { seri++; gun = gun.AddDays(-1); }
        return seri;
    }

    // Bu haftanın (Pazartesi başlangıçlı) 7 günü ve o gün antrenman var mı?
    public static List<(string Kisa, DateTime Gun, bool Yapildi, bool Bugun)> Hafta(IEnumerable<DateTime> tarihler, DateTime bugun)
    {
        var gunler = tarihler.Select(t => t.Date).ToHashSet();
        var fark = ((int)bugun.DayOfWeek + 6) % 7; // Pazartesi = 0
        var pazartesi = bugun.Date.AddDays(-fark);
        string[] adlar = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };
        return Enumerable.Range(0, 7)
            .Select(i => (adlar[i], pazartesi.AddDays(i), gunler.Contains(pazartesi.AddDays(i)), pazartesi.AddDays(i) == bugun.Date))
            .ToList();
    }
}
