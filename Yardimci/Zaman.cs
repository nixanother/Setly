namespace PTApp.Yardimci;

public static class Zaman
{
    // "az önce", "5 dk", "3 sa", "2 gün" gibi kısa gösterim
    public static string Once(DateTime tarih)
    {
        var fark = DateTime.Now - tarih;
        if (fark.TotalMinutes < 1) return "az önce";
        if (fark.TotalMinutes < 60) return $"{(int)fark.TotalMinutes} dk";
        if (fark.TotalHours < 24) return $"{(int)fark.TotalHours} sa";
        if (fark.TotalDays < 7) return $"{(int)fark.TotalDays} gün";
        return tarih.ToString("dd.MM.yyyy");
    }

    // Sunucu nerede olursa olsun Türkiye saati
    public static DateTime TurkiyeSimdi()
    {
        foreach (var kimlik in new[] { "Europe/Istanbul", "Turkey Standard Time" })
        {
            try { return TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(kimlik)); }
            catch { }
        }
        return DateTime.UtcNow.AddHours(3);
    }

    public static string Selam(DateTime simdi) => simdi.Hour switch
    {
        < 6 => "İyi geceler",
        < 12 => "Günaydın",
        < 18 => "İyi günler",
        _ => "İyi akşamlar"
    };

    public static string GunAdi(DateTime t) => t.DayOfWeek switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    // Programlardaki gün ön ekleri ("Pzt · Leg Press" gibi)
    public static string[] GunOnEkleri(DateTime t) => t.DayOfWeek switch
    {
        DayOfWeek.Monday => new[] { "Pzt", "Pazartesi" },
        DayOfWeek.Tuesday => new[] { "Salı", "Sal" },
        DayOfWeek.Wednesday => new[] { "Çrş", "Çarşamba", "Çar" },
        DayOfWeek.Thursday => new[] { "Prş", "Perşembe", "Per" },
        DayOfWeek.Friday => new[] { "Cuma", "Cum" },
        DayOfWeek.Saturday => new[] { "Cmt", "Cumartesi" },
        _ => new[] { "Paz", "Pazar" }
    };
}
