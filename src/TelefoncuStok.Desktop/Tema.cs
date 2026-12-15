namespace TelefoncuStok.Desktop;

// Tum ekranlarin renk, yazi tipi ve ortak denetim tanimlari.
internal static class Tema
{
    public static readonly Color Koyu = Color.FromArgb(30, 27, 75);
    public static readonly Color KoyuAcik = Color.FromArgb(49, 46, 104);
    public static readonly Color Birincil = Color.FromArgb(79, 70, 229);
    public static readonly Color BirincilKoyu = Color.FromArgb(67, 56, 202);
    public static readonly Color BirincilSoluk = Color.FromArgb(224, 231, 255);
    public static readonly Color Zemin = Color.FromArgb(245, 246, 250);
    public static readonly Color Metin = Color.FromArgb(31, 41, 55);
    public static readonly Color SolukMetin = Color.FromArgb(107, 114, 128);
    public static readonly Color Kenar = Color.FromArgb(229, 231, 235);
    public static readonly Color Basari = Color.FromArgb(21, 128, 61);
    public static readonly Color Uyari = Color.FromArgb(180, 83, 9);

    public static readonly Font Govde = new("Segoe UI", 10F);
    public static readonly Font Kucuk = new("Segoe UI", 9F);
    public static readonly Font KucukKalin = new("Segoe UI Semibold", 9F);
    public static readonly Font AltBaslik = new("Segoe UI Semibold", 12F);
    public static readonly Font Baslik = new("Segoe UI Semibold", 18F);

    public static Button BirincilDugme(string metin)
    {
        var dugme = TemelDugme(metin);
        dugme.BackColor = Birincil;
        dugme.ForeColor = Color.White;
        dugme.FlatAppearance.BorderSize = 0;
        dugme.FlatAppearance.MouseOverBackColor = BirincilKoyu;
        return dugme;
    }

    public static Button IkincilDugme(string metin)
    {
        var dugme = TemelDugme(metin);
        dugme.BackColor = Color.White;
        dugme.ForeColor = Metin;
        dugme.FlatAppearance.BorderColor = Kenar;
        dugme.FlatAppearance.MouseOverBackColor = Zemin;
        return dugme;
    }

    private static Button TemelDugme(string metin) => new()
    {
        Text = metin,
        FlatStyle = FlatStyle.Flat,
        Font = KucukKalin,
        Height = 38,
        MinimumSize = new Size(110, 38),
        Cursor = Cursors.Hand,
        UseVisualStyleBackColor = false,
    };

    public static Label Etiket(string metin, Font yazi, Color renk, int azamiGenislik = 0) => new()
    {
        Text = metin,
        Font = yazi,
        ForeColor = renk,
        AutoSize = true,
        MaximumSize = new Size(azamiGenislik, 0),
        Margin = new Padding(0, 0, 0, 6),
    };

    // Denetimleri alt alta dizen, yuksekligi icerige gore ayarlanan duzen.
    public static TableLayoutPanel Yigin()
    {
        var yigin = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
        };
        yigin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return yigin;
    }

    public static T Alan<T>(TableLayoutPanel yigin, string etiket, T alan) where T : Control
    {
        yigin.Controls.Add(new Label
        {
            Text = etiket,
            Font = KucukKalin,
            ForeColor = SolukMetin,
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 3),
        });
        alan.Dock = DockStyle.Fill;
        alan.Margin = new Padding(0, 0, 0, 4);
        yigin.Controls.Add(alan);
        return alan;
    }

    // Tum tablolarin ortak gorunumu.
    public static DataGridView Tablo()
    {
        var tablo = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Kenar,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 40,
        };
        tablo.RowTemplate.Height = 34;
        tablo.DefaultCellStyle.SelectionBackColor = BirincilSoluk;
        tablo.DefaultCellStyle.SelectionForeColor = Metin;
        tablo.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        tablo.ColumnHeadersDefaultCellStyle.BackColor = Zemin;
        tablo.ColumnHeadersDefaultCellStyle.ForeColor = SolukMetin;
        tablo.ColumnHeadersDefaultCellStyle.SelectionBackColor = Zemin;
        tablo.ColumnHeadersDefaultCellStyle.Font = KucukKalin;
        tablo.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        return tablo;
    }

    // Tabloya sutun ekler; sayisal sutunlar saga yaslanir.
    public static void Sutun(DataGridView tablo, string ad, string baslik, float agirlik = 100, bool sayi = false)
    {
        var i = tablo.Columns.Add(ad, baslik);
        tablo.Columns[i].FillWeight = agirlik;
        if (sayi)
            tablo.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    public static readonly Color KritikZemin = Color.FromArgb(254, 242, 242);
    public static readonly Color Hata = Color.FromArgb(185, 28, 28);

    public static Control SayfaBasligi(string baslik, string aciklama)
    {
        var yigin = Yigin();
        yigin.Padding = new Padding(0, 0, 0, 12);
        yigin.Controls.Add(Etiket(baslik, Baslik, Metin));
        yigin.Controls.Add(Etiket(aciklama, Govde, SolukMetin));
        return yigin;
    }
}

internal sealed class KartPanel : Panel
{
    public KartPanel()
    {
        BackColor = Color.White;
        Padding = new Padding(20);
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(Tema.Kenar);
        e.Graphics.DrawRectangle(kalem, 0, 0, Width - 1, Height - 1);
    }
}

internal sealed class Cubuk : Control
{
    private readonly double _oran;

    public Cubuk(double oran)
    {
        _oran = Math.Clamp(oran, 0, 1);
        Height = 10;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Tema.BirincilSoluk);
        using var firca = new SolidBrush(Tema.Birincil);
        e.Graphics.FillRectangle(firca, 0, 0, (int)(Width * _oran), Height);
    }
}
