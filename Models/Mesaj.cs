namespace PTApp.Models;

// Koç ile sporcusu arasındaki birebir mesaj
public class Mesaj
{
    public int MesajId { get; set; }
    public int GonderenId { get; set; }   // Kullanici.KullaniciId
    public int AliciId { get; set; }      // Kullanici.KullaniciId
    public string Metin { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.Now;
    public bool Okundu { get; set; }
}
