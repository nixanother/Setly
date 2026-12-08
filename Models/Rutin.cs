namespace PTApp.Models;

public class Rutin
{
    public int RutinId { get; set; }
    public int KocId { get; set; }
    public string Baslik { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string? GorselYolu { get; set; }
}