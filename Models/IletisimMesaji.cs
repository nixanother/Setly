namespace PTApp.Models;

// İletişim sayfasındaki formdan gelen mesajlar
public class IletisimMesaji
{
    public int IletisimMesajiId { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Konu { get; set; } = "";
    public string Mesaj { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.Now;
    public int? KullaniciId { get; set; }   // giriş yapmış biri gönderdiyse
}
