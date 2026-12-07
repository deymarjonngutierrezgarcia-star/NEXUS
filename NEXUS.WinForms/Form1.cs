using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Misión_2_Nexus_V2._0;

namespace NEXUS.WinForms;

/// <summary>Portada cinematográfica de NEXUS con arte de cueva dibujado en pixel art.</summary>
public partial class Form1 : Form
{
    private readonly CaveMenuBackground _scene = new();

    public Form1()
    {
        Text = "NEXUS | Operacion Umbral";
        ClientSize = new Size(1280, 760);
        MinimumSize = new Size(1040, 660);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(7, 10, 22);

        _scene.Dock = DockStyle.Fill;
        Controls.Add(_scene);
        CrearInterfaz();
        FormClosed += (_, _) => _scene.Dispose();
    }

    private void CrearInterfaz()
    {
        var eyebrow = Etiqueta("NEXUS  //  PROTOCOLO DE EXPLORACION", 12, Color.FromArgb(87, 218, 255), 600, true);
        eyebrow.SetBounds(62, 66, 500, 26);
        _scene.Controls.Add(eyebrow);

        var titulo = Etiqueta("NEXUS", 58, Color.White, 900, true);
        titulo.SetBounds(56, 98, 465, 84);
        _scene.Controls.Add(titulo);

        var subtitulo = Etiqueta("LA FRONTERA ESTA COLAPSANDO", 16, Color.FromArgb(197, 211, 232), 700, true);
        subtitulo.SetBounds(64, 184, 470, 34);
        _scene.Controls.Add(subtitulo);

        var descripcion = Etiqueta("Cruza el umbral. Sobrevive a lo desconocido.", 11, Color.FromArgb(147, 165, 191), 400, false);
        descripcion.SetBounds(64, 218, 470, 28);
        _scene.Controls.Add(descripcion);

        var nombreLabel = Etiqueta("IDENTIFICACION DEL EXPLORADOR", 9, Color.FromArgb(126, 220, 240), 700, true);
        nombreLabel.SetBounds(64, 278, 430, 22);
        _scene.Controls.Add(nombreLabel);

        txtNombre = new TextBox
        {
            PlaceholderText = "Escribe tu nombre o indicativo",
            Font = new Font("Segoe UI", 13, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(12, 21, 39),
            BorderStyle = BorderStyle.FixedSingle,
            MaxLength = 20
        };
        txtNombre.SetBounds(62, 304, 425, 44);
        txtNombre.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) IniciarPartida(); };
        _scene.Controls.Add(txtNombre);

        btnIniciar = CrearBoton("▶   INICIAR EXPEDICION", true);
        btnIniciar.SetBounds(62, 369, 425, 54);
        btnIniciar.Click += btnIniciar_Click;
        _scene.Controls.Add(btnIniciar);

        btnExploradores = CrearBoton("▤   PARTIDAS GUARDADAS", false);
        btnExploradores.SetBounds(62, 438, 205, 46);
        btnExploradores.Click += btnExploradores_Click;
        _scene.Controls.Add(btnExploradores);

        btnAcercaDe = CrearBoton("◉   ARCHIVO NEXUS", false);
        btnAcercaDe.SetBounds(282, 438, 205, 46);
        btnAcercaDe.Click += btnAcercaDe_Click;
        _scene.Controls.Add(btnAcercaDe);

        btnSalir = CrearBoton("SALIR DE LA SIMULACION", false);
        btnSalir.SetBounds(62, 500, 425, 42);
        btnSalir.Click += button4_Click;
        _scene.Controls.Add(btnSalir);

        var alerta = Etiqueta("!  SEÑAL DIMENSIONAL INESTABLE", 9, Color.FromArgb(255, 151, 116), 700, true);
        alerta.SetBounds(62, 570, 430, 24);
        _scene.Controls.Add(alerta);

        var controls = Etiqueta("A / D   MOVER     ESPACIO   SALTAR     J   DISPARAR     1 / 2   CAMBIAR ARMA", 9,
            Color.FromArgb(171, 190, 214), 700, true);
        controls.SetBounds(62, 675, 790, 25);
        controls.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        _scene.Controls.Add(controls);

        _scene.Resize += (_, _) =>
        {
            int w = _scene.ClientSize.Width;
            int h = _scene.ClientSize.Height;
            controls.Top = h - 38;
            btnIniciar.Width = Math.Min(425, Math.Max(360, w / 3));
        };
    }

    private static Label Etiqueta(string text, float size, Color color, int weight, bool bold) => new()
    {
        Text = text,
        Font = new Font("Bahnschrift", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoSize = false,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private static Button CrearBoton(string text, bool principal) => new()
    {
        Text = text,
        Font = new Font("Bahnschrift", principal ? 12 : 9.5f, FontStyle.Bold),
        ForeColor = principal ? Color.FromArgb(5, 17, 30) : Color.FromArgb(208, 224, 242),
        BackColor = principal ? Color.FromArgb(93, 224, 244) : Color.FromArgb(19, 29, 49),
        FlatStyle = FlatStyle.Flat,
        Cursor = Cursors.Hand,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(16, 0, 0, 0),
        FlatAppearance =
        {
            BorderColor = principal ? Color.FromArgb(164, 249, 255) : Color.FromArgb(58, 84, 116),
            BorderSize = 1,
            MouseOverBackColor = principal ? Color.FromArgb(136, 240, 251) : Color.FromArgb(31, 52, 79),
            MouseDownBackColor = Color.FromArgb(47, 164, 200)
        }
    };

    private void btnIniciar_Click(object? sender, EventArgs e) => IniciarPartida();

    private void IniciarPartida()
    {
        string nombre = txtNombre.Text.Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            MessageBox.Show("Escribe tu nombre o indicativo para iniciar.", "NEXUS");
            txtNombre.Focus();
            return;
        }
        if (nombre.Length < 3 || nombre.Length > 20)
        {
            MessageBox.Show("El nombre debe tener entre 3 y 20 caracteres.", "NEXUS");
            txtNombre.Focus(); txtNombre.SelectAll();
            return;
        }
        try
        {
            var bd = new ConexionBD();
            int id = bd.GuardarPartida(nombre, 1, 0, "En curso");
            var partida = bd.ObtenerPartidaPorId(id) ?? new PartidaGuardada
            {
                IdPartida = id,
                NombreJugador = nombre,
                Nivel = 1,
                EstadoActual = "En curso"
            };
            Hide();
            using (var juego = new FormJuego(partida)) juego.ShowDialog(this);
            Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show("No se pudo iniciar. Revisa la conexion con SQL Server:\n" + ex.Message, "NEXUS");
        }
    }

    private void btnExploradores_Click(object? sender, EventArgs e)
    {
        try
        {
            var partidas = new ConexionBD().ObtenerPartidas();
            if (partidas.Count == 0) { MessageBox.Show("Todavia no hay expediciones guardadas.", "NEXUS"); return; }
            var sb = new System.Text.StringBuilder();
            foreach (var p in partidas.Take(10))
                sb.AppendLine($"#{p.IdPartida}   {p.NombreJugador}   NIVEL {p.Nivel}   {p.Puntuacion} PTS   {p.EstadoActual}");
            MessageBox.Show(sb.ToString(), "NEXUS | Partidas guardadas");
        }
        catch (Exception ex) { MessageBox.Show("No se pudo conectar con SQL Server:\n" + ex.Message, "NEXUS"); }
    }

    private void btnAcercaDe_Click(object? sender, EventArgs e) => MessageBox.Show(
        "NEXUS | Operacion Umbral\nAventura dimensional de exploracion y combate.\n\nDesarrollado por Jhonn Deymar Gutierrez Garcia.",
        "Archivo NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void button4_Click(object? sender, EventArgs e) => Application.Exit();
    private void Form1_Load(object? sender, EventArgs e) { }
    private void lblTitulo_Click(object? sender, EventArgs e) { }

    private sealed class CaveMenuBackground : Control
    {
        private readonly System.Windows.Forms.Timer _pulse = new() { Interval = 40 };
        private int _tick;

        public CaveMenuBackground()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            _pulse.Tick += (_, _) => { _tick++; Invalidate(); };
            _pulse.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _pulse.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int w = ClientSize.Width, h = ClientSize.Height;
            using (var bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(7, 11, 24), Color.FromArgb(21, 19, 40), 20f))
                g.FillRectangle(bg, ClientRectangle);
            PintarCuevas(g, w, h);
            PintarPortal(g, w, h);
            PintarSoldado(g, (int)(w * .69), (int)(h * .67));
            PintarParticulas(g, w, h);
            using var sombra = new LinearGradientBrush(new Rectangle(0, 0, Math.Min(w, 670), h), Color.FromArgb(155, 4, 9, 20), Color.FromArgb(0, 4, 9, 20), 0f);
            g.FillRectangle(sombra, 0, 0, Math.Min(w, 670), h);
            using var rule = new Pen(Color.FromArgb(44, 114, 191, 225), 1);
            g.DrawLine(rule, 54, h - 60, w - 55, h - 60);
        }

        private void PintarCuevas(Graphics g, int w, int h)
        {
            var rand = new Random(54);
            using var rock = new SolidBrush(Color.FromArgb(42, 36, 58));
            using var rockLight = new SolidBrush(Color.FromArgb(75, 61, 82));
            using var edge = new SolidBrush(Color.FromArgb(112, 81, 117));
            Point[] left = { new(0, 0), new((int)(w * .48), 0), new((int)(w * .44), 55), new((int)(w * .38), 78), new((int)(w * .35), 115), new((int)(w * .29), 142), new((int)(w * .27), 195), new((int)(w * .22), 230), new((int)(w * .19), 305), new((int)(w * .12), 344), new((int)(w * .10), h), new(0, h) };
            g.FillPolygon(rock, left);
            Point[] right = { new((int)(w * .82), 0), new(w, 0), new(w, h), new((int)(w * .88), h), new((int)(w * .87), (int)(h * .74)), new((int)(w * .82), (int)(h * .68)), new((int)(w * .80), (int)(h * .55)), new((int)(w * .84), (int)(h * .43)), new((int)(w * .79), (int)(h * .32)), new((int)(w * .82), 0) };
            g.FillPolygon(rock, right);
            for (int i = 0; i < 105; i++)
            {
                int x = rand.Next(w), y = rand.Next(h);
                bool edgeZone = x < w * .25 || x > w * .83 || y < 45;
                if (!edgeZone) continue;
                int size = rand.Next(8, 27);
                g.FillRectangle(i % 4 == 0 ? edge : i % 3 == 0 ? rockLight : rock, x, y, size, size / 2 + 3);
            }
            using var ground = new SolidBrush(Color.FromArgb(28, 26, 42));
            g.FillRectangle(ground, 0, h - 28, w, 28);
            using var ledge = new SolidBrush(Color.FromArgb(105, 76, 111));
            g.FillRectangle(ledge, 0, h - 32, w, 5);
            PintarPlataforma(g, (int)(w * .55), (int)(h * .79), (int)(w * .13));
            PintarPlataforma(g, (int)(w * .74), (int)(h * .70), (int)(w * .12));
        }

        private static void PintarPlataforma(Graphics g, int x, int y, int width)
        {
            using var stone = new SolidBrush(Color.FromArgb(75, 55, 88));
            using var lip = new SolidBrush(Color.FromArgb(165, 118, 172));
            g.FillRectangle(stone, x, y, width, 24);
            g.FillRectangle(lip, x, y, width, 5);
            using var shade = new SolidBrush(Color.FromArgb(37, 30, 51));
            for (int i = x + 10; i < x + width; i += 27) g.FillRectangle(shade, i, y + 12, 12, 10);
        }

        private void PintarPortal(Graphics g, int w, int h)
        {
            int x = (int)(w * .76), y = (int)(h * .18), pw = Math.Max(82, (int)(w * .09)), ph = (int)(h * .62);
            int pulse = 25 + (int)(12 * Math.Sin(_tick * .045));
            using var aura = new SolidBrush(Color.FromArgb(pulse, 49, 148, 255));
            using var outer = new Pen(Color.FromArgb(65, 84, 181, 255), 8);
            using var rim = new Pen(Color.FromArgb(200, 115, 224, 255), 3);
            using var inside = new LinearGradientBrush(new Rectangle(x, y, pw, ph), Color.FromArgb(13, 78, 188), Color.FromArgb(101, 233, 255), 0f);
            g.FillEllipse(aura, x - 60, y - 42, pw + 120, ph + 84);
            g.DrawEllipse(outer, x - 13, y - 8, pw + 26, ph + 16);
            g.FillEllipse(inside, x, y, pw, ph);
            g.DrawEllipse(rim, x, y, pw, ph);
            using var streak = new Pen(Color.FromArgb(120, 235, 255, 255), 2);
            using var labelFont = new Font("Bahnschrift", 9, FontStyle.Bold);
            for (int i = 0; i < 9; i++)
            {
                int sy = y + 20 + ((i * 61 + _tick * 2) % Math.Max(1, ph - 30));
                int sx = x + 8 + (i * 19) % Math.Max(10, pw - 16);
                g.DrawLine(streak, sx, sy, sx + 5, sy - 11);
            }
            using var label = new SolidBrush(Color.FromArgb(198, 232, 255));
            g.DrawString("UMBRAL // 01", labelFont, label, x - 14, y + ph + 15);
        }

        private static void PintarSoldado(Graphics g, int x, int y)
        {
            using var shadow = new SolidBrush(Color.FromArgb(85, 0, 0, 0));
            using var armor = new SolidBrush(Color.FromArgb(43, 78, 94));
            using var light = new SolidBrush(Color.FromArgb(91, 143, 153));
            using var helmet = new SolidBrush(Color.FromArgb(155, 73, 76));
            using var visor = new SolidBrush(Color.FromArgb(83, 228, 255));
            using var dark = new SolidBrush(Color.FromArgb(17, 24, 36));
            using var weaponGlow = new SolidBrush(Color.FromArgb(55, 213, 255));
            g.FillEllipse(shadow, x - 20, y + 80, 94, 18);
            g.FillRectangle(dark, x + 4, y + 57, 19, 35);
            g.FillRectangle(dark, x + 32, y + 57, 19, 35);
            g.FillRectangle(armor, x, y + 25, 55, 45);
            g.FillRectangle(light, x + 5, y + 31, 11, 29);
            g.FillRectangle(helmet, x + 6, y, 42, 32);
            g.FillRectangle(dark, x + 1, y + 7, 9, 20);
            g.FillRectangle(visor, x + 28, y + 12, 18, 7);
            g.FillRectangle(dark, x + 39, y + 37, 50, 9);
            g.FillRectangle(weaponGlow, x + 78, y + 34, 21, 15);
            g.FillRectangle(dark, x + 17, y + 40, 12, 9);
        }

        private void PintarParticulas(Graphics g, int w, int h)
        {
            using var mote = new SolidBrush(Color.FromArgb(145, 97, 221, 255));
            for (int i = 0; i < 38; i++)
            {
                int x = (i * 113 + _tick * (i % 3 + 1)) % Math.Max(1, w);
                int y = (i * 67 + h - _tick * (i % 2 + 1)) % Math.Max(1, h);
                g.FillRectangle(mote, x, y, i % 7 == 0 ? 4 : 2, i % 7 == 0 ? 4 : 2);
            }
        }
    }
}
