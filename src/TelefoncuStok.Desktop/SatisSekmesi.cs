using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

// [KH-07a] Satis ekrani: urun sec, adet gir, istersen indirimli fiyat yaz, satisi tamamla.
public sealed class SatisSekmesi : UserControl
{
    private readonly Servisler _s;
    private readonly ComboBox _urun = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _stok = Tema.Etiket("", Tema.Kucuk, Tema.SolukMetin);
    private readonly NumericUpDown _adet = new() { Minimum = 1, Maximum = 1 };
    private readonly NumericUpDown _fiyat = Arayuz.ParaKutusu();
    private readonly Label _toplam = Tema.Etiket("0,00 ₺", Tema.Baslik, Tema.Basari);
    private readonly DataGridView _sonSatislar = Tema.Tablo();

    public SatisSekmesi(Servisler servisler)
    {
        _s = servisler;

        var form = Tema.Yigin();
        Tema.Alan(form, "Ürün", _urun);
        _stok.Margin = new Padding(0, 0, 0, 4);
        form.Controls.Add(_stok);
        Tema.Alan(form, "Adet", _adet);
        Tema.Alan(form, "Birim fiyat (₺) — indirim için değiştirebilirsiniz", _fiyat);
        form.Controls.Add(Tema.Etiket("Toplam", Tema.KucukKalin, Tema.SolukMetin));
        form.Controls.Add(_toplam);
        var sat = Tema.BirincilDugme("Satışı tamamla");
        sat.Dock = DockStyle.Fill;
        sat.Margin = new Padding(0, 10, 0, 0);
        form.Controls.Add(sat);

        var solKart = new KartPanel { Dock = DockStyle.Left, Width = 400 };
        solKart.Controls.Add(form);

        Tema.Sutun(_sonSatislar, "tarih", "Tarih", 80);
        Tema.Sutun(_sonSatislar, "urun", "Ürün", 200);
        Tema.Sutun(_sonSatislar, "adet", "Adet", 35, sayi: true);
        Tema.Sutun(_sonSatislar, "toplam", "Toplam", 70, sayi: true);
        Tema.Sutun(_sonSatislar, "satici", "Satan", 70);
        var sagKart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        sagKart.Controls.Add(_sonSatislar);
        var sagBaslik = Tema.Etiket("Son satışlar", Tema.AltBaslik, Tema.Metin);
        sagBaslik.Dock = DockStyle.Top;
        sagBaslik.Padding = new Padding(0, 0, 0, 8);
        var sag = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 0, 0) };
        sag.Controls.Add(sagKart);
        sag.Controls.Add(sagBaslik);

        var govde = new Panel { Dock = DockStyle.Fill };
        govde.Controls.Add(sag);
        govde.Controls.Add(solKart);

        Controls.Add(govde);
        Controls.Add(Tema.SayfaBasligi("Satış", "Satılan adet stoktan kendiliğinden düşer. Stoktan fazlası satılamaz."));

        _urun.SelectedIndexChanged += (_, _) => UrunSecildi();
        _adet.ValueChanged += (_, _) => ToplamiYaz();
        _fiyat.ValueChanged += (_, _) => ToplamiYaz();
        sat.Click += (_, _) => SatisYap();
    }

    public void Yenile()
    {
        var seciliId = (_urun.SelectedItem as Urun)?.Id;
        Arayuz.Dene(() =>
        {
            var stoktakiler = _s.Urunler.Listele().Where(u => u.StokAdedi > 0).ToList();
            _urun.Items.Clear();
            foreach (var u in stoktakiler)
                _urun.Items.Add(u); // ComboBox, Urun.ToString() ile gosterir
            var i = stoktakiler.FindIndex(u => u.Id == seciliId);
            if (stoktakiler.Count > 0)
                _urun.SelectedIndex = Math.Max(i, 0);
            else
                _stok.Text = "Stokta satılabilecek ürün yok.";

            _sonSatislar.Rows.Clear();
            foreach (var s in _s.Satis.SonSatislar())
                _sonSatislar.Rows.Add(Arayuz.Tarih(s.Tarih), s.UrunAdi, s.Adet, Arayuz.Para(s.Toplam), s.SaticiAdi);
        });
    }

    private void UrunSecildi()
    {
        if (_urun.SelectedItem is not Urun u)
            return;
        _adet.Maximum = u.StokAdedi; // stoktan fazlasi secilemez
        _adet.Value = 1;
        _fiyat.Value = Arayuz.Sinirla(_fiyat, u.SatisFiyati);
        _stok.Text = $"Stok: {u.StokAdedi} adet (kritik seviye: {u.KritikStok})";
        _stok.ForeColor = u.KritikMi ? Tema.Hata : Tema.SolukMetin;
        ToplamiYaz();
    }

    private void ToplamiYaz() => _toplam.Text = Arayuz.Para(_adet.Value * _fiyat.Value);

    // [KH-07a] "Satisi tamamla" -> SatisServisi.SatisYap [KH-07b]
    private void SatisYap()
    {
        if (_urun.SelectedItem is not Urun u)
            return;
        decimal? ozelFiyat = _fiyat.Value != u.SatisFiyati ? _fiyat.Value : null;
        Satis? satis = null;
        if (!Arayuz.Dene(() => satis = _s.Satis.SatisYap(u.Id, (int)_adet.Value, ozelFiyat)))
            return;
        MessageBox.Show(this, $"Satış tamamlandı.\n\n{satis!.UrunAdi}\n{satis.Adet} adet × {Arayuz.Para(satis.BirimFiyat)} = {Arayuz.Para(satis.Toplam)}",
            "Satış", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Yenile();
    }
}
