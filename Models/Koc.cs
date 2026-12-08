namespace PTApp.Models;

public class Koc
{
    public int KocId { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Uzmanlik { get; set; } = "";
    public string Unvan { get; set; } = "";
    public string Tanitim { get; set; } = "";
    public string? ProfilFoto { get; set; }   // dosya yolu

    public List<Musteri> Musteriler { get; set; } = new();
    public List<Rutin> Rutinler { get; set; } = new();
}