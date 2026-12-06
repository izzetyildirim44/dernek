using DernekTakip.Servisler;
using Microsoft.AspNetCore.Mvc;

namespace DernekTakip.Pages.Kullanicilar;

public class IndexModel : DernekSayfa
{
    public IndexModel(Depo depo) : base(depo) { }

    public List<KullaniciKayit> Liste { get; private set; } = [];
    public int KullaniciSayisi { get; private set; }
    public SayfaCubugu Sayfalar { get; private set; } = SayfaCubugu.Olustur(0, 1, "/Kullanicilar");
    public bool SifrePencere { get; private set; }
    [BindProperty] public int Id { get; set; }
    [BindProperty] public string Ad { get; set; } = "";
    [BindProperty] public string KullaniciAdi { get; set; } = "";
    [BindProperty] public string Sifre { get; set; } = "";
    [BindProperty] public string Rol { get; set; } = Oturum.Kullanici;

    void ListeYukle(int sayfa = 1)
    {
        KullaniciSayisi = Depo.KullaniciSay(DernekId, Sistem);
        Sayfalar = SayfaCubugu.Olustur(KullaniciSayisi, sayfa, Yol("/Kullanicilar"));
        Liste = Depo.KullaniciListe(DernekId, Sistem, Sayfalar.Atla, SayfaCubugu.Boyut);
    }

    public void OnGet(int? id, int sayfa = 1, int sifre = 0, string? tamam = null)
    {
        Tamam = tamam switch
        {
            "eklendi" => "Yeni kullanıcı eklendi.",
            "guncellendi" => "Kullanıcı bilgileri güncellendi.",
            "sifre" => "Kullanıcı bilgileri ve şifresi başarıyla güncellendi.",
            "kendi-sifre" => "Şifreniz başarıyla değiştirildi.",
            "silindi" => "Kullanıcı silindi.",
            _ => Tamam
        };

        ListeYukle(sayfa);

        if (sifre == 1)
        {
            SifrePencere = true;
            return;
        }

        if (id is null || !Yonetici) return;
        var k = Depo.KullaniciGetir(id.Value, DernekId, Sistem);
        if (k is null) return;
        Id = k.Id;
        Ad = k.Ad;
        KullaniciAdi = k.KullaniciAdi;
        Rol = k.Rol;
        Sifre = "";
    }

    public IActionResult OnPostSifreDegistir(
        [FromForm] string? MevcutSifre,
        [FromForm] string? YeniSifre,
        [FromForm] string? YeniSifreTekrar)
    {
        try
        {
            Depo.KullaniciSifreDegistir(User.KullaniciId(), MevcutSifre, YeniSifre, YeniSifreTekrar);
            return LocalRedirect(Yol("/Kullanicilar?tamam=kendi-sifre"));
        }
        catch (Exception ex)
        {
            Uyari = ex.Message;
            ListeYukle();
            SifrePencere = true;
            return Page();
        }
    }

    public IActionResult OnPostKaydet()
    {
        if (!Yonetici) return Forbid();
        try
        {
            if (!Sistem && Rol == Oturum.Sistem) Rol = Oturum.Yonetici;
            if (Id == 0)
            {
                var did = Rol == Oturum.Sistem ? (int?)null : DernekId;
                Depo.KullaniciEkle(did, Ad, KullaniciAdi, Sifre, Rol);
                return LocalRedirect(Yol("/Kullanicilar?tamam=eklendi"));
            }

            var mevcut = Depo.KullaniciGetir(Id, DernekId, Sistem);
            if (mevcut is null)
                return Forbid();
            if (!Sistem && Id == User.KullaniciId())
                Rol = mevcut.Rol;

            var sifreDegisti = !string.IsNullOrWhiteSpace(Sifre);
            Depo.KullaniciGuncelle(Id, Ad, KullaniciAdi, Sifre, Rol);
            return LocalRedirect(Yol(sifreDegisti ? "/Kullanicilar?tamam=sifre" : "/Kullanicilar?tamam=guncellendi"));
        }
        catch (Exception ex)
        {
            Uyari = ex.Message;
            ListeYukle();
            return Page();
        }
    }

    public IActionResult OnPostSil()
    {
        if (!Yonetici) return Forbid();
        try
        {
            if (Depo.KullaniciGetir(Id, DernekId, Sistem) is null)
                return Forbid();
            if (Depo.KullaniciSay(DernekId, Sistem) <= 1)
                throw new InvalidOperationException("Son kullanıcı silinemez.");
            Depo.KullaniciSil(Id, User.KullaniciId());
            return LocalRedirect(Yol("/Kullanicilar?tamam=silindi"));
        }
        catch (Exception ex)
        {
            Uyari = ex.Message;
            ListeYukle();
            return Page();
        }
    }
}
