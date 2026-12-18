using System.Security.Claims;
using PTApp.Models;

namespace PTApp.Yardimci;

// Giriş yapan kullanıcının bilgilerini kolayca okumak için yardımcı metotlar.
// Controller'larda ve View'larda User.KocId(), User.MusteriId() şeklinde kullanılır.
public static class KullaniciBilgisi
{
    public static bool KocMu(this ClaimsPrincipal user) => user.IsInRole("Koc");

    public static bool AdminMi(this ClaimsPrincipal user) => user.IsInRole("Admin");

    public static bool MusteriMi(this ClaimsPrincipal user) => user.IsInRole("Musteri");

    public static int? KocId(this ClaimsPrincipal user) => SayiOku(user, "KocId");

    public static int? MusteriId(this ClaimsPrincipal user) => SayiOku(user, "MusteriId");

    // Hesabın kendi numarası (sosyal kısımda kullanılır)
    public static int? KullaniciId(this ClaimsPrincipal user) => SayiOku(user, ClaimTypes.NameIdentifier);

    // Müşterinin ilerleme bilgilerini bu kullanıcı görebilir mi?
    // Herkese açıksa herkes; gizliyse sadece müşterinin kendisi ve koçu görür.
    public static bool IlerlemeGorebilir(this ClaimsPrincipal user, Musteri musteri)
    {
        if (!musteri.IlerlemeGizli) return true;
        if (user.MusteriId() == musteri.MusteriId) return true;
        var kocId = user.KocId();
        return kocId != null && kocId == musteri.SecilenKocId;
    }

    private static int? SayiOku(ClaimsPrincipal user, string tur)
    {
        var deger = user.FindFirst(tur)?.Value;
        return int.TryParse(deger, out var id) ? id : null;
    }
}
