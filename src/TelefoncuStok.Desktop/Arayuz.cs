using System.Globalization;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

internal static class Arayuz
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // Is katmaninin kullaniciya yonelik hatalarini tek yerde mesaja cevirir.
    public static bool Dene(Action islem)
    {
        try
        {
            islem();
            return true;
        }
        catch (IsKuraliHatasi hata)
        {
            MessageBox.Show(hata.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (YetkisizErisimHatasi hata)
        {
            MessageBox.Show(hata.Message, "Yetkisiz işlem", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return false;
    }

    public static string RolAdi(Rol rol) => rol switch
    {
        Rol.Yonetici => "Yönetici",
        Rol.Satici => "Satıcı",
        _ => "Müşteri",
    };

    // Yuzde: "%12,5"
    public static string Oran(decimal yuzde) => "%" + yuzde.ToString("0.0", Turkce);

    public static string Para(decimal tutar) => tutar.ToString("N2", Turkce) + " ₺";

    // Tarihler veritabaninda UTC tutulur, ekranda yerel saat gosterilir.
    public static string Tarih(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm", Turkce);

    public static NumericUpDown ParaKutusu() => new()
    {
        Maximum = 10_000_000,
        DecimalPlaces = 2,
        ThousandsSeparator = true,
        Increment = 10,
    };

    public static NumericUpDown SayiKutusu(int azami, int asgari = 0) => new()
    {
        Minimum = asgari,
        Maximum = azami,
    };

    public static decimal Sinirla(NumericUpDown kutu, decimal deger) => Math.Clamp(deger, kutu.Minimum, kutu.Maximum);

    // Kucuk bir pencerede sayi ister (stok girisi icin). Vazgecilirse null.
    public static int? SayiSor(IWin32Window sahip, string baslik, string soru, int asgari, int azami)
    {
        using var form = new Form
        {
            Text = baslik,
            Font = Tema.Govde,
            BackColor = Color.White,
            ClientSize = new Size(380, 170),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            Padding = new Padding(20),
        };
        var yigin = Tema.Yigin();
        var kutu = Tema.Alan(yigin, soru, SayiKutusu(azami, asgari));
        kutu.Value = asgari;
        var tamam = Tema.BirincilDugme("Tamam");
        tamam.DialogResult = DialogResult.OK;
        var iptal = Tema.IkincilDugme("Vazgeç");
        iptal.DialogResult = DialogResult.Cancel;
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft };
        dugmeler.Controls.Add(iptal);
        dugmeler.Controls.Add(tamam);
        form.Controls.Add(yigin);
        form.Controls.Add(dugmeler);
        form.AcceptButton = tamam;
        form.CancelButton = iptal;
        return form.ShowDialog(sahip) == DialogResult.OK ? (int)kutu.Value : null;
    }

    // Raporlardaki kucuk ozet kartlari: baslik + buyuk deger.
    public static (KartPanel Kart, Label Deger) OzetKarti(string baslik)
    {
        var kart = new KartPanel { Width = 172, Height = 82, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(14, 10, 14, 10) };
        var deger = Tema.Etiket("-", Tema.AltBaslik, Tema.Metin);
        deger.Dock = DockStyle.Top;
        var etiket = Tema.Etiket(baslik, Tema.Kucuk, Tema.SolukMetin);
        etiket.Dock = DockStyle.Top;
        kart.Controls.Add(deger);
        kart.Controls.Add(etiket);
        return (kart, deger);
    }
}
