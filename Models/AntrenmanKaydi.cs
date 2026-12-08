namespace PTApp.Models;

// Sporcunun tamamladığı bir antrenman günü (panodaki "Antrenmanı Bitir" ile kaydedilir)
public class AntrenmanKaydi
{
    public int AntrenmanKaydiId { get; set; }

    public int MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;
    public string Baslik { get; set; } = "";          // "Cuma antrenmanı" gibi
    public string Hareketler { get; set; } = "";      // yapılan hareketlerin adları (satır satır)
    public int TamamlananHareket { get; set; }
    public int ToplamHareket { get; set; }
    public int? SureDakika { get; set; }
    public string Not { get; set; } = "";
}
