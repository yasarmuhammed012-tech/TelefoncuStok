using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

// [KH-04a / KH-05a] Urun ekleme ve duzenleme penceresi (ayni form iki is gorur).
// Secilen kategoriye gore yalnizca ilgili alanlar gorunur.
public sealed class UrunForm : Form
{
    private readonly UrunServisi _urunler;
    private readonly Urun? _mevcut;

    private readonly ComboBox _kategori = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _ad = new();
    private readonly TextBox _marka = new();
    private readonly NumericUpDown _alis = Arayuz.ParaKutusu();
    private readonly NumericUpDown _satis = Arayuz.ParaKutusu();
    private readonly NumericUpDown _stok = Arayuz.SayiKutusu(100_000);
    private readonly NumericUpDown _kritik = Arayuz.SayiKutusu(10_000);
    private readonly NumericUpDown _depolama = Arayuz.SayiKutusu(4096);
    private readonly NumericUpDown _ram = Arayuz.SayiKutusu(64);
    private readonly TextBox _renk = new();
    private readonly TextBox _uyumlu = new();
    private readonly TextBox _malzeme = new();
    private readonly NumericUpDown _watt = Arayuz.SayiKutusu(500);
    private readonly CheckBox _kablosuz = new() { Text = "Kablosuz (Bluetooth)", AutoSize = true };

    private readonly TableLayoutPanel _tablo = new() { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(20, 16, 20, 0), AutoScroll = true };
    private readonly Dictionary<Control, Label> _etiketler = [];

    public UrunForm(UrunServisi urunler, Urun? mevcut)
    {
        _urunler = urunler;
        _mevcut = mevcut;

        Text = mevcut is null ? "Yeni ürün" : "Ürünü düzenle";
        Font = Tema.Govde;
        BackColor = Color.White;
        ClientSize = new Size(500, 600);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        _tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        foreach (var k in Kategoriler.Tumu)
            _kategori.Items.Add(k);
        _kategori.Enabled = mevcut is null; // var olan urunun turu degistirilemez
        _kategori.SelectedIndexChanged += (_, _) => AlanlariGoster();

        Satir("Kategori", _kategori);
        Satir("Ürün adı *", _ad);
        Satir("Marka", _marka);
        Satir("Alış fiyatı (₺)", _alis);
        Satir("Satış fiyatı (₺)", _satis);
        Satir("Stok adedi", _stok);
        Satir("Kritik seviye", _kritik);
        Satir("Depolama (GB)", _depolama);
        Satir("RAM (GB)", _ram);
        Satir("Renk", _renk);
        Satir("Uyumlu model", _uyumlu);
        Satir("Malzeme", _malzeme);
        Satir("Güç (Watt)", _watt);
        Satir("Bağlantı", _kablosuz);

        var kaydet = Tema.BirincilDugme("Kaydet");
        var iptal = Tema.IkincilDugme("Vazgeç");
        iptal.DialogResult = DialogResult.Cancel;
        kaydet.Click += (_, _) => Kaydet();
        AcceptButton = kaydet;
        CancelButton = iptal;

        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 58, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(14, 10, 14, 10) };
        alt.Controls.Add(iptal);
        alt.Controls.Add(kaydet);
        Controls.Add(_tablo);
        Controls.Add(alt);

        _kritik.Value = 3;
        if (mevcut is null)
            _kategori.SelectedIndex = 0;
        else
            NesnedenForma(mevcut);
        AlanlariGoster();
    }

    private void Satir(string etiket, Control alan)
    {
        var lbl = new Label { Text = etiket, AutoSize = true, ForeColor = Tema.SolukMetin, Font = Tema.KucukKalin, Margin = new Padding(0, 9, 6, 3) };
        alan.Margin = new Padding(0, 4, 0, 4);
        if (alan is not CheckBox)
            alan.Dock = DockStyle.Fill;
        _tablo.Controls.Add(lbl);
        _tablo.Controls.Add(alan);
        _etiketler[alan] = lbl;
    }

    private void Goster(Control alan, bool gorunur)
    {
        alan.Visible = gorunur;
        _etiketler[alan].Visible = gorunur;
    }

    private void AlanlariGoster()
    {
        var kategori = _kategori.SelectedItem as string;
        var telefon = kategori == Kategoriler.Telefon;
        Goster(_depolama, telefon);
        Goster(_ram, telefon);
        Goster(_renk, telefon);
        Goster(_uyumlu, !telefon);
        Goster(_malzeme, kategori == Kategoriler.Kilif);
        Goster(_watt, kategori == Kategoriler.SarjAleti);
        Goster(_kablosuz, kategori == Kategoriler.Kulaklik);
    }

    private void NesnedenForma(Urun u)
    {
        _kategori.SelectedItem = u.Kategori;
        _ad.Text = u.Ad;
        _marka.Text = u.Marka;
        _alis.Value = Arayuz.Sinirla(_alis, u.AlisFiyati);
        _satis.Value = Arayuz.Sinirla(_satis, u.SatisFiyati);
        _stok.Value = Arayuz.Sinirla(_stok, u.StokAdedi);
        _kritik.Value = Arayuz.Sinirla(_kritik, u.KritikStok);

        // Cok bicimlilik: nesnenin gercek turune gore farkli alanlar doldurulur.
        switch (u)
        {
            case Telefon t:
                _depolama.Value = Arayuz.Sinirla(_depolama, t.DepolamaGb);
                _ram.Value = Arayuz.Sinirla(_ram, t.RamGb);
                _renk.Text = t.Renk;
                break;
            case Aksesuar a:
                _uyumlu.Text = a.UyumluModel;
                if (a is Kilif k) _malzeme.Text = k.Malzeme;
                if (a is SarjAleti s) _watt.Value = Arayuz.Sinirla(_watt, s.Watt);
                if (a is Kulaklik ku) _kablosuz.Checked = ku.Kablosuz;
                break;
        }
    }

    // Ekrandaki degerlerle YENI bir nesne olusturulur; boylece hata olursa elimizdeki nesne bozulmaz.
    private Urun FormdanNesneye()
    {
        var u = UrunFabrikasi.Olustur((string)_kategori.SelectedItem!); // [KH-04b]
        u.Id = _mevcut?.Id ?? 0;
        u.Ad = _ad.Text;
        u.Marka = _marka.Text;
        u.AlisFiyati = _alis.Value;
        u.SatisFiyati = _satis.Value;
        u.StokAdedi = (int)_stok.Value;
        u.KritikStok = (int)_kritik.Value;
        switch (u)
        {
            case Telefon t:
                t.DepolamaGb = (int)_depolama.Value;
                t.RamGb = (int)_ram.Value;
                t.Renk = _renk.Text.Trim();
                break;
            case Aksesuar a:
                a.UyumluModel = _uyumlu.Text.Trim();
                if (a is Kilif k) k.Malzeme = _malzeme.Text.Trim();
                if (a is SarjAleti s) s.Watt = (int)_watt.Value;
                if (a is Kulaklik ku) ku.Kablosuz = _kablosuz.Checked;
                break;
        }
        return u;
    }

    // [KH-04c / KH-05b] Kaydet: servis kurallara bakar; hata olursa pencere acik kalir.
    private void Kaydet()
    {
        var tamam = Arayuz.Dene(() =>
        {
            var urun = FormdanNesneye();
            if (_mevcut is null)
                _urunler.Ekle(urun);
            else
                _urunler.Guncelle(urun);
        });
        if (tamam)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
