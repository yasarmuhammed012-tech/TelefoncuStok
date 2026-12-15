using TelefoncuStok.Business;

namespace TelefoncuStok.Desktop;

// [KH-09a] Raporlar (yalnizca yonetici): tarih araligi, ozet kartlari ve dort tablo.
public sealed class RaporlarSekmesi : UserControl
{
    private readonly RaporServisi _rapor;
    private readonly UrunServisi _urunler;
    private readonly DateTimePicker _bas = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DateTimePicker _bit = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly Label _ciro, _kar, _satis, _stokDegeri, _kritik;
    private readonly DataGridView _satislar = Tema.Tablo();
    private readonly DataGridView _enCok = Tema.Tablo();
    private readonly DataGridView _kategori = Tema.Tablo();
    private readonly DataGridView _kritikTablo = Tema.Tablo();

    public RaporlarSekmesi(RaporServisi rapor, UrunServisi urunler)
    {
        _rapor = rapor;
        _urunler = urunler;

        var bugun = rapor.Bugun().ToDateTime(TimeOnly.MinValue);
        _bas.Value = bugun.AddDays(-13);
        _bit.Value = bugun;

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, WrapContents = false };
        ust.Controls.Add(Tema.Etiket("Başlangıç", Tema.KucukKalin, Tema.SolukMetin));
        ust.Controls.Add(_bas);
        ust.Controls.Add(Tema.Etiket("Bitiş", Tema.KucukKalin, Tema.SolukMetin));
        ust.Controls.Add(_bit);
        foreach (var c in ust.Controls.OfType<Label>())
            c.Margin = new Padding(8, 8, 6, 0);
        var goster = Tema.BirincilDugme("Göster");
        var bugunDugme = Tema.IkincilDugme("Bugün");
        var son30 = Tema.IkincilDugme("Son 30 gün");
        foreach (var d in new[] { goster, bugunDugme, son30 })
        {
            d.Margin = new Padding(8, 0, 0, 0);
            ust.Controls.Add(d);
        }
        goster.Click += (_, _) => Yenile();
        bugunDugme.Click += (_, _) => { _bas.Value = _bit.Value = bugun; Yenile(); };
        son30.Click += (_, _) => { _bas.Value = bugun.AddDays(-29); _bit.Value = bugun; Yenile(); };

        var kartlar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 96, WrapContents = false, Padding = new Padding(0, 4, 0, 10) };
        (KartPanel Kart, Label Deger) Kart(string baslik)
        {
            var k = Arayuz.OzetKarti(baslik);
            kartlar.Controls.Add(k.Kart);
            return k;
        }
        _ciro = Kart("Ciro").Deger;
        _kar = Kart("Kâr").Deger;
        _satis = Kart("Satış / adet").Deger;
        _stokDegeri = Kart("Stok değeri (alış)").Deger;
        _kritik = Kart("Kritik ürün").Deger;

        Tema.Sutun(_satislar, "tarih", "Tarih", 70);
        Tema.Sutun(_satislar, "urun", "Ürün", 200);
        Tema.Sutun(_satislar, "adet", "Adet", 30, sayi: true);
        Tema.Sutun(_satislar, "fiyat", "Birim fiyat", 60, sayi: true);
        Tema.Sutun(_satislar, "toplam", "Toplam", 60, sayi: true);
        Tema.Sutun(_satislar, "kar", "Kâr", 60, sayi: true);
        Tema.Sutun(_satislar, "satan", "Satan", 60);
        foreach (var t in new[] { _enCok, _kategori })
        {
            Tema.Sutun(t, "ad", t == _enCok ? "Ürün" : "Kategori", 220);
            Tema.Sutun(t, "adet", "Satılan adet", 50, sayi: true);
            Tema.Sutun(t, "ciro", "Ciro", 70, sayi: true);
            Tema.Sutun(t, "kar", "Kâr", 70, sayi: true);
        }
        Tema.Sutun(_kritikTablo, "kategori", "Kategori", 60);
        Tema.Sutun(_kritikTablo, "urun", "Ürün", 220);
        Tema.Sutun(_kritikTablo, "stok", "Stok", 40, sayi: true);
        Tema.Sutun(_kritikTablo, "kritik", "Kritik sev.", 50, sayi: true);
        Tema.Sutun(_kritikTablo, "durum", "Durum", 60);

        var sekmeler = new TabControl { Dock = DockStyle.Fill, Font = Tema.Govde };
        foreach (var (ad, tablo) in new[] { ("Satışlar", _satislar), ("En çok satanlar", _enCok), ("Kategoriler", _kategori), ("Kritik stok", _kritikTablo) })
        {
            var sayfa = new TabPage(ad) { BackColor = Color.White };
            sayfa.Controls.Add(tablo);
            sekmeler.TabPages.Add(sayfa);
        }

        Controls.Add(sekmeler);
        Controls.Add(kartlar);
        Controls.Add(ust);
        Controls.Add(Tema.SayfaBasligi("Raporlar", "Seçilen tarih aralığındaki satışlar ve güncel stok durumu."));
        sekmeler.BringToFront();
    }

    // [KH-09b] Raporlari hesaplatip ekrana basar.
    public void Yenile()
    {
        var bas = DateOnly.FromDateTime(_bas.Value);
        var bit = DateOnly.FromDateTime(_bit.Value);
        Arayuz.Dene(() =>
        {
            var ozet = _rapor.Ozet(bas, bit); // [KH-09c]
            _ciro.Text = Arayuz.Para(ozet.Ciro);
            _kar.Text = Arayuz.Para(ozet.Kar);
            _satis.Text = $"{ozet.SatisSayisi} / {ozet.SatilanAdet}";
            _stokDegeri.Text = Arayuz.Para(ozet.StokDegeri);
            _kritik.Text = ozet.KritikUrunSayisi.ToString();
            _kritik.ForeColor = ozet.KritikUrunSayisi > 0 ? Tema.Hata : Tema.Basari;

            _satislar.Rows.Clear();
            foreach (var s in _rapor.Satislar(bas, bit))
                _satislar.Rows.Add(Arayuz.Tarih(s.Tarih), s.UrunAdi, s.Adet, Arayuz.Para(s.BirimFiyat), Arayuz.Para(s.Toplam), Arayuz.Para(s.Kar), s.SaticiAdi);

            _enCok.Rows.Clear();
            foreach (var g in _rapor.EnCokSatanlar(bas, bit))
                _enCok.Rows.Add(g.Ad, g.Adet, Arayuz.Para(g.Ciro), Arayuz.Para(g.Kar));

            _kategori.Rows.Clear();
            foreach (var g in _rapor.KategoriBazli(bas, bit))
                _kategori.Rows.Add(g.Ad, g.Adet, Arayuz.Para(g.Ciro), Arayuz.Para(g.Kar));

            _kritikTablo.Rows.Clear();
            foreach (var u in _urunler.KritikStoktakiler()) // [KH-08c]
                _kritikTablo.Rows.Add(u.Kategori, u.DetayBilgisi(), u.StokAdedi, u.KritikStok, u.StokAdedi == 0 ? "TÜKENDİ" : "Sipariş ver");
        });
    }
}
