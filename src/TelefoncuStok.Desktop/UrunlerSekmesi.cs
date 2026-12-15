using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

// [KH-02a] Urun listesi, arama, kategori filtresi ve yonetici islemleri.
public sealed class UrunlerSekmesi : UserControl
{
    private const string TumKategoriler = "Tüm kategoriler";

    private readonly Servisler _s;
    private readonly DataGridView _tablo = Tema.Tablo();
    private readonly TextBox _arama = new() { PlaceholderText = "Ad, marka veya uyumlu model", Width = 280 };
    private readonly ComboBox _kategori = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox _stok = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly ComboBox _siralama = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };

    // [KH-14b] Stok durumu ve siralama secenekleri (ekranda gorunen ad, is katmanindaki deger)
    private static readonly (string Ad, StokDurumu Deger)[] StokSecenekleri =
        [("Tüm stoklar", StokDurumu.Tumu), ("Stokta olanlar", StokDurumu.Stokta), ("Kritik stok", StokDurumu.Kritik), ("Tükenenler", StokDurumu.Tukendi)];
    private static readonly (string Ad, UrunSiralama Deger)[] SiralamaSecenekleri =
        [("Kategori ve ad", UrunSiralama.Ad), ("En çok satan", UrunSiralama.EnCokSatan), ("Kâr % (yüksekten)", UrunSiralama.KarYuzdesiYuksek),
         ("Kâr % (düşükten)", UrunSiralama.KarYuzdesiDusuk), ("Fiyat (yüksekten)", UrunSiralama.FiyatAzalan), ("Stok (azdan)", UrunSiralama.StokAz)];
    private readonly Label _durum = Tema.Etiket("", Tema.KucukKalin, Tema.SolukMetin);

    public UrunlerSekmesi(Servisler servisler)
    {
        _s = servisler;
        var yonetici = servisler.Oturum.Rol == Rol.Yonetici;

        Tema.Sutun(_tablo, "no", "No", 32, sayi: true);
        Tema.Sutun(_tablo, "kategori", "Kategori", 70);
        Tema.Sutun(_tablo, "urun", "Ürün", 280);
        Tema.Sutun(_tablo, "alis", "Geliş fiyatı", 75, sayi: true);
        Tema.Sutun(_tablo, "satis", "Satış", 75, sayi: true);
        Tema.Sutun(_tablo, "birimKar", "Birim kâr", 70, sayi: true);
        Tema.Sutun(_tablo, "karYuzde", "Kâr %", 50, sayi: true);
        Tema.Sutun(_tablo, "satilan", "30 günde satılan", 60, sayi: true);
        Tema.Sutun(_tablo, "stok", "Stok", 45, sayi: true);
        Tema.Sutun(_tablo, "kritik", "Kritik sev.", 55, sayi: true);

        _kategori.Items.Add(TumKategoriler);
        foreach (var k in Kategoriler.Tumu)
            _kategori.Items.Add(k);
        _kategori.SelectedIndex = 0;
        foreach (var (ad, _) in StokSecenekleri)
            _stok.Items.Add(ad);
        _stok.SelectedIndex = 0;
        foreach (var (ad, _) in SiralamaSecenekleri)
            _siralama.Items.Add(ad);
        _siralama.SelectedIndex = 0;

        // [KH-03] Her harf yazildiginda ve kategori degistiginde liste yenilenir.
        _arama.TextChanged += (_, _) => Yenile();
        _kategori.SelectedIndexChanged += (_, _) => Yenile();
        _stok.SelectedIndexChanged += (_, _) => Yenile();
        _siralama.SelectedIndexChanged += (_, _) => Yenile();

        var filtre = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, WrapContents = false };
        filtre.Controls.Add(_arama);
        filtre.Controls.Add(_kategori);
        filtre.Controls.Add(_stok);
        filtre.Controls.Add(_siralama);
        if (yonetici)
        {
            var yeni = Tema.BirincilDugme("+ Yeni ürün");
            var duzenle = Tema.IkincilDugme("Düzenle");
            var stokGirisi = Tema.IkincilDugme("Stok girişi");
            var sil = Tema.IkincilDugme("Sil");
            yeni.Click += (_, _) => YeniUrun();             // [KH-04]
            duzenle.Click += (_, _) => Duzenle();           // [KH-05]
            stokGirisi.Click += (_, _) => StokGirisi();     // [KH-10]
            sil.Click += (_, _) => Sil();                   // [KH-06]
            _tablo.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Duzenle(); };
            foreach (var d in new[] { yeni, duzenle, stokGirisi, sil })
            {
                d.Margin = new Padding(8, 0, 0, 0);
                filtre.Controls.Add(d);
            }
        }

        _durum.Dock = DockStyle.Bottom;
        _durum.Padding = new Padding(4, 8, 0, 0);
        _durum.Height = 30;
        _durum.AutoSize = false;

        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        kart.Controls.Add(_tablo);

        Controls.Add(kart);
        Controls.Add(_durum);
        Controls.Add(filtre);
        Controls.Add(Tema.SayfaBasligi("Ürünler",
            "Geliş fiyatı, kâr yüzdesi ve son 30 günün satışları." + (yonetici ? " Çift tıklayarak düzenleyebilirsiniz." : "")));
        kart.BringToFront();
    }

    // [KH-02a] Tabloyu doldurur; kritik stoktaki satirlar kirmizi gorunur.
    public void Yenile()
    {
        var kategori = _kategori.SelectedIndex > 0 ? (string)_kategori.SelectedItem! : null;
        Arayuz.Dene(() =>
        {
            // [KH-03a / KH-14c] Filtreye uyan urunler, kar yuzdesi ve son 30 gunun satisiyla
            var filtre = new UrunFiltresi(_arama.Text, kategori, Stok: StokSecenekleri[_stok.SelectedIndex].Deger,
                Siralama: SiralamaSecenekleri[_siralama.SelectedIndex].Deger);
            var liste = _s.Rapor.UrunPerformanslari(filtre);
            var urunler = liste.Select(p => p.Urun).ToList();
            _tablo.Rows.Clear();
            foreach (var p in liste)
            {
                var u = p.Urun;
                var i = _tablo.Rows.Add(u.Id, u.Kategori, u.DetayBilgisi(), Arayuz.Para(u.AlisFiyati),
                    Arayuz.Para(u.SatisFiyati), Arayuz.Para(u.BirimKar), Arayuz.Oran(u.KarYuzdesi),
                    p.SatilanAdet > 0 ? p.SatilanAdet.ToString() : "–", u.StokAdedi, u.KritikStok);
                var satir = _tablo.Rows[i];
                satir.Tag = u;
                satir.Cells["karYuzde"].Style.ForeColor = u.KarYuzdesi < 10 ? Tema.Hata : u.KarYuzdesi < 25 ? Tema.Uyari : Tema.Basari;
                if (u.KritikMi) // [KH-08f]
                {
                    satir.DefaultCellStyle.BackColor = Tema.KritikZemin;
                    satir.DefaultCellStyle.ForeColor = Tema.Hata;
                }
            }

            var kritik = _s.Urunler.KritikStoktakiler();
            var enCokSatan = liste.Where(p => p.SatilanAdet > 0).MaxBy(p => p.SatilanAdet);
            var ozet = $"{urunler.Count} ürün · ortalama kâr {Arayuz.Oran(liste.Count == 0 ? 0 : liste.Average(p => p.KarYuzdesi))}"
                + (enCokSatan is null ? "" : $" · en çok satan: {enCokSatan.Urun.Ad} ({enCokSatan.SatilanAdet} adet)") + ". ";
            _durum.Text = kritik.Count == 0
                ? ozet + "Kritik stokta ürün yok."
                : ozet + $"Kritik stokta {kritik.Count} ürün var: "
                  + string.Join(", ", kritik.Take(4).Select(k => $"{k.Ad} ({k.StokAdedi})")) + (kritik.Count > 4 ? " …" : "");
            _durum.ForeColor = kritik.Count == 0 ? Tema.Basari : Tema.Hata;
        });
    }

    private Urun? Secili()
    {
        if (_tablo.CurrentRow?.Tag is Urun u)
            return u;
        MessageBox.Show(this, "Lütfen tablodan bir ürün seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return null;
    }

    // [KH-04] Yeni urun penceresi.
    private void YeniUrun()
    {
        using var form = new UrunForm(_s.Urunler, null);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    // [KH-05] Duzenleme penceresi.
    private void Duzenle()
    {
        if (Secili() is not { } u)
            return;
        using var form = new UrunForm(_s.Urunler, u);
        form.ShowDialog(this);
        Yenile();
    }

    // [KH-10] Mal kabulu (stok girisi).
    private void StokGirisi()
    {
        if (Secili() is not { } u)
            return;
        var adet = Arayuz.SayiSor(this, "Stok girişi", $"{u.DetayBilgisi()} — gelen adet", 1, 10_000);
        if (adet is null)
            return;
        if (Arayuz.Dene(() => _s.Urunler.StokGirisi(u.Id, adet.Value)))
            Yenile();
    }

    // [KH-06] Silme (onay sorulur).
    private void Sil()
    {
        if (Secili() is not { } u)
            return;
        var cevap = MessageBox.Show(this, $"'{u.DetayBilgisi()}' silinsin mi?\nGeçmiş satış kayıtları raporlarda kalır.",
            "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (cevap == DialogResult.Yes && Arayuz.Dene(() => _s.Urunler.Sil(u.Id)))
            Yenile();
    }
}
