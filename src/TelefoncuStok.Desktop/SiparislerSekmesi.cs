using TelefoncuStok.Business;
using TelefoncuStok.Domain;

namespace TelefoncuStok.Desktop;

// [KH-11g] Dukkan: musteri siparisleri. Siparis asama asama ilerletilir ya da iptal edilir.
public sealed class SiparislerSekmesi : UserControl
{
    private readonly SiparisServisi _siparisler;
    private readonly DataGridView _tablo = Tema.Tablo();
    private readonly Label _durum = Tema.Etiket("", Tema.KucukKalin, Tema.SolukMetin);
    private readonly Button _ilerlet = Tema.BirincilDugme("Sonraki aşama");
    private readonly Button _iptal = Tema.IkincilDugme("İptal et");

    public SiparislerSekmesi(SiparisServisi siparisler)
    {
        _siparisler = siparisler;

        Tema.Sutun(_tablo, "no", "No", 30, sayi: true);
        Tema.Sutun(_tablo, "tarih", "Tarih", 70);
        Tema.Sutun(_tablo, "musteri", "Müşteri", 80);
        Tema.Sutun(_tablo, "urunler", "Ürünler", 220);
        Tema.Sutun(_tablo, "toplam", "Toplam", 60, sayi: true);
        Tema.Sutun(_tablo, "durum", "Durum", 60);
        _tablo.SelectionChanged += (_, _) => DugmeleriAyarla();

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, WrapContents = false };
        _iptal.Margin = new Padding(8, 0, 0, 0);
        ust.Controls.Add(_ilerlet);
        ust.Controls.Add(_iptal);
        _ilerlet.Click += (_, _) => Islem(id => _siparisler.Ilerlet(id), null);
        _iptal.Click += (_, _) => Islem(id => _siparisler.IptalEt(id), "Sipariş iptal edilsin mi? Ürünler stoğa geri eklenir.");

        _durum.Dock = DockStyle.Bottom;
        _durum.AutoSize = false;
        _durum.Height = 30;
        _durum.Padding = new Padding(4, 8, 0, 0);

        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
        kart.Controls.Add(_tablo);
        Controls.Add(kart);
        Controls.Add(_durum);
        Controls.Add(ust);
        Controls.Add(Tema.SayfaBasligi("Siparişler", "Web mağazasından gelen müşteri siparişleri."));
        kart.BringToFront();
    }

    public void Yenile()
    {
        var seciliId = (_tablo.CurrentRow?.Tag as Siparis)?.Id;
        Arayuz.Dene(() =>
        {
            var liste = _siparisler.TumSiparisler();
            _tablo.Rows.Clear();
            foreach (var s in liste)
            {
                var urunler = string.Join(", ", s.Kalemler.Select(k => $"{k.Adet}× {k.UrunAdi}"));
                var i = _tablo.Rows.Add(s.Id, Arayuz.Tarih(s.Tarih), s.MusteriAdi, urunler, Arayuz.Para(s.Toplam), Siparis.DurumAdi(s.Durum));
                _tablo.Rows[i].Tag = s;
                if (s.Id == seciliId)
                    _tablo.CurrentCell = _tablo.Rows[i].Cells[0];
            }
            var bekleyen = liste.Count(s => s.Durum == SiparisDurumu.Alindi);
            _durum.Text = liste.Count == 0
                ? "Henüz sipariş yok. Müşteriler web mağazasından sipariş verdikçe burada görünür."
                : $"{liste.Count} sipariş, {bekleyen} tanesi hazırlanmayı bekliyor.";
        });
        DugmeleriAyarla();
    }

    private void DugmeleriAyarla()
    {
        var s = _tablo.CurrentRow?.Tag as Siparis;
        _ilerlet.Enabled = s?.IlerletilebilirMi == true;
        _ilerlet.Text = s is { IlerletilebilirMi: true } ? "→ " + Siparis.DurumAdi(s.Durum + 1) : "Sonraki aşama";
        _iptal.Enabled = s?.IptalEdilebilirMi == true;
    }

    private void Islem(Action<int> islem, string? onaySorusu)
    {
        if (_tablo.CurrentRow?.Tag is not Siparis s)
            return;
        if (onaySorusu is not null &&
            MessageBox.Show(this, onaySorusu, $"Sipariş #{s.Id}", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        if (Arayuz.Dene(() => islem(s.Id)))
            Yenile();
    }
}
