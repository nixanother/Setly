namespace PTApp.Models;

// Giriş yapan hesap. Rol "Koc" ise KocId, "Musteri" ise MusteriId dolu olur.
public class Kullanici
{
    public int KullaniciId { get; set; }
    public string Eposta { get; set; } = "";
    public string SifreHash { get; set; } = "";
    public string Rol { get; set; } = "Musteri"; // "Koc" veya "Musteri"

    public int? KocId { get; set; }
    public int? MusteriId { get; set; }
}
