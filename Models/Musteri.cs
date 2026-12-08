namespace PTApp.Models;

public class Musteri
{
    public int MusteriId { get; set; }
    public string AdSoyad { get; set; } = "";
    public int? SecilenKocId { get; set; }
    public Koc? SecilenKoc { get; set; }

    // true ise kilo ve ilerleme notları başkalarına gösterilmez
    public bool IlerlemeGizli { get; set; }

    // Sosyal profil (12. hafta)
    public string? ProfilFoto { get; set; }
    public string Biyografi { get; set; } = "";

    public List<AtananProgram> Programlar { get; set; } = new();
    public List<Ilerleme> Ilerlemeler { get; set; } = new();
}
