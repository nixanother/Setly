using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace PTApp.Data;

// Yerel SQLite veritabanını SİLMEDEN günceller:
// modelde olup veritabanında olmayan tabloları, indeksleri ve sütunları ekler.
// Kullanıcıların eklediği kayıtlar (yeni hesaplar, gönderiler, kilo kayıtları...) korunur.
public static class SemaGuncelleyici
{
    public static void SqliteGuncelle(AppDbContext db)
    {
        // 1) Eksik tablolar ve indeksler: EF'nin oluşturma betiğini "IF NOT EXISTS" ile çalıştır
        var betik = db.Database.GenerateCreateScript();
        foreach (var parca in betik.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var komut = parca.Trim();
            if (komut.Length == 0) continue;
            komut = komut
                .Replace("CREATE TABLE \"", "CREATE TABLE IF NOT EXISTS \"")
                .Replace("CREATE UNIQUE INDEX \"", "CREATE UNIQUE INDEX IF NOT EXISTS \"")
                .Replace("CREATE INDEX \"", "CREATE INDEX IF NOT EXISTS \"");
            try { db.Database.ExecuteSqlRaw(komut); }
            catch { /* indeks, henüz eklenmemiş bir sütuna bağlıysa aşağıda sütun eklenince sorun kalmaz */ }
        }

        // 2) Var olan tablolarda eksik sütunlar
        var baglanti = db.Database.GetDbConnection();
        var acikti = baglanti.State == ConnectionState.Open;
        if (!acikti) baglanti.Open();
        try
        {
            foreach (var tur in db.Model.GetEntityTypes())
            {
                var tablo = tur.GetTableName();
                if (tablo == null) continue;

                var mevcutSutunlar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var komut = baglanti.CreateCommand())
                {
                    komut.CommandText = $"PRAGMA table_info(\"{tablo}\")";
                    using var okuyucu = komut.ExecuteReader();
                    while (okuyucu.Read()) mevcutSutunlar.Add(okuyucu.GetString(1));
                }
                if (mevcutSutunlar.Count == 0) continue; // tablo yoksa 1. adımda oluşturuldu

                var tabloKimligi = StoreObjectIdentifier.Table(tablo, tur.GetSchema());
                foreach (var ozellik in tur.GetProperties())
                {
                    var sutun = ozellik.GetColumnName(tabloKimligi);
                    if (sutun == null || mevcutSutunlar.Contains(sutun)) continue;

                    var tip = ozellik.GetColumnType();
                    var bosOlamaz = ozellik.IsNullable ? "" : $" NOT NULL DEFAULT {Varsayilan(ozellik.ClrType)}";
                    using var ekle = baglanti.CreateCommand();
                    ekle.CommandText = $"ALTER TABLE \"{tablo}\" ADD COLUMN \"{sutun}\" {tip}{bosOlamaz}";
                    ekle.ExecuteNonQuery();
                }
            }
        }
        finally
        {
            if (!acikti) baglanti.Close();
        }
    }

    private static string Varsayilan(Type tur)
    {
        if (tur == typeof(string)) return "''";
        if (tur == typeof(DateTime)) return "'0001-01-01 00:00:00'";
        return "0"; // int, double, bool
    }
}
