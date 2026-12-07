using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Misión_2_Nexus_V2._0;

namespace NEXUS.WinForms;

/// <summary>Primer prototipo jugable: cueva dimensional dibujada en pixel art.</summary>
public partial class FormJuego : Form
{
    private readonly ConexionBD _bd = new();
    private readonly PartidaGuardada _partidaActual;
    private readonly System.Windows.Forms.Timer _reloj = new() { Interval = 16 };
    private readonly HashSet<Keys> _teclas = new();
    private readonly List<Rectangle> _plataformas = new();
    private readonly List<RectangleF> _celdas = new();
    private readonly List<(RectangleF area, float velocidad, Color color, int vida)> _disparos = new();
    private readonly Panel _escena = new();
    private readonly Label _ayuda = new();
    private readonly Button _guardar = new();
    private readonly Button _volver = new();
    private float _x = 85, _y = 346, _vx, _vy;
    private bool _suelo, _mirandoDerecha = true;
    private bool _plasmaSeleccionado;
    private bool _plasmaInfinito;
    private int _ticksInfinito;
    private RectangleF _nucleoEspecial;
    private bool _nucleoDisponible;
    private int _energiaPlasma = 40;
    private int _energiaMaxima = 100;
    private int _fragmentos;
    private int _estadoMensaje;
    private string _mensaje = "Encuentra energia y alcanza el portal";

    public FormJuego(PartidaGuardada partida)
    {
        _partidaActual = partida ?? throw new ArgumentNullException(nameof(partida));
        Text = "NEXUS - Cueva dimensional";
        ClientSize = new Size(1000, 620);
        MinimumSize = new Size(820, 560);
        BackColor = Color.FromArgb(8, 10, 22);
        KeyPreview = true;
        DoubleBuffered = true;

        _escena.SetBounds(0, 0, 1000, 540);
        _escena.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _escena.BackColor = Color.FromArgb(8, 10, 22);
        _escena.Paint += PintarEscena;
        _escena.Resize += (_, _) => CrearNivel();
        Controls.Add(_escena);

        _ayuda.Text = "A/D o ←/→ mover   ESPACIO saltar   J disparar   1 rifle   2 plasma   F5 guardar";
        _ayuda.ForeColor = Color.FromArgb(200, 219, 237);
        _ayuda.BackColor = Color.FromArgb(12, 17, 34);
        _ayuda.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        _ayuda.TextAlign = ContentAlignment.MiddleCenter;
        _ayuda.SetBounds(0, 540, 720, 62);
        _ayuda.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        Controls.Add(_ayuda);

        _guardar.Text = "Guardar";
        _guardar.SetBounds(735, 551, 100, 40);
        _guardar.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        _guardar.Click += (_, _) => GuardarPartida();
        Controls.Add(_guardar);
        _volver.Text = "Volver";
        _volver.SetBounds(845, 551, 100, 40);
        _volver.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        _volver.Click += (_, _) => Close();
        Controls.Add(_volver);

        KeyDown += TeclaPresionada;
        KeyUp += TeclaSoltada;
        _reloj.Tick += ActualizarJuego;
        Shown += (_, _) => { CrearNivel(); _escena.Focus(); _reloj.Start(); };
        FormClosed += (_, _) => _reloj.Dispose();
    }

    private void CrearNivel()
    {
        int w = Math.Max(760, _escena.ClientSize.Width);
        int floor = Math.Max(420, _escena.ClientSize.Height - 65);
        _plataformas.Clear();
        _plataformas.Add(new Rectangle(0, floor, w, 100));
        _plataformas.Add(new Rectangle(w / 5, floor - 75, 145, 24));
        _plataformas.Add(new Rectangle(w * 2 / 5, floor - 145, 150, 24));
        _plataformas.Add(new Rectangle(w * 3 / 5, floor - 70, 155, 24));
        _plataformas.Add(new Rectangle(w * 4 / 5, floor - 135, Math.Max(120, w / 5), 24));
        _celdas.Clear();
        _celdas.Add(new RectangleF(w / 5 + 56, floor - 122, 24, 24));
        _celdas.Add(new RectangleF(w * 3 / 5 + 54, floor - 117, 24, 24));
        _celdas.Add(new RectangleF(w * 4 / 5 + 68, floor - 182, 24, 24));
        _nucleoEspecial = new RectangleF(w / 2 - 3, floor - 194, 30, 30);
        _nucleoDisponible = true;
        _escena.Invalidate();
    }

    private void TeclaPresionada(object? sender, KeyEventArgs e)
    {
        _teclas.Add(e.KeyCode);
        if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) _plasmaSeleccionado = false;
        if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2) _plasmaSeleccionado = true;
        if (e.KeyCode is Keys.J or Keys.X) Disparar();
        if (e.KeyCode == Keys.Space && _suelo) { _vy = -11.5f; _suelo = false; }
        if (e.KeyCode == Keys.F5) GuardarPartida();
        if (e.KeyCode is Keys.Left or Keys.Right or Keys.A or Keys.D or Keys.Space) e.SuppressKeyPress = true;
    }

    private void TeclaSoltada(object? sender, KeyEventArgs e) => _teclas.Remove(e.KeyCode);

    private void ActualizarJuego(object? sender, EventArgs e)
    {
        bool izquierda = _teclas.Contains(Keys.Left) || _teclas.Contains(Keys.A);
        bool derecha = _teclas.Contains(Keys.Right) || _teclas.Contains(Keys.D);
        _vx = izquierda == derecha ? 0 : izquierda ? -4.2f : 4.2f;
        if (_vx != 0) _mirandoDerecha = _vx > 0;
        float viejoY = _y;
        _x = Math.Clamp(_x + _vx, 8, _escena.ClientSize.Width - 48);
        _vy = Math.Min(12, _vy + .52f);
        _y += _vy;
        _suelo = false;
        RectangleF jugador = new(_x + 5, _y + 5, 27, 40);
        foreach (var p in _plataformas)
        {
            if (_vy >= 0 && viejoY + 45 <= p.Top + 5 && jugador.Right > p.Left && jugador.Left < p.Right && jugador.Bottom >= p.Top)
            {
                _y = p.Top - 45; _vy = 0; _suelo = true; jugador.Y = _y + 5;
            }
        }
        if (_y > _escena.ClientSize.Height) { _x = 85; _y = 300; _vy = 0; _mensaje = "Caida dimensional: vuelve a intentarlo"; }

        for (int i = _celdas.Count - 1; i >= 0; i--)
        {
            if (!jugador.IntersectsWith(_celdas[i])) continue;
            _celdas.RemoveAt(i);
            _energiaPlasma = Math.Min(100, _energiaPlasma + 30);
            _fragmentos++;
            _mensaje = "+30 energia de plasma";
            _estadoMensaje = 100;
        }
        if (_nucleoDisponible && jugador.IntersectsWith(_nucleoEspecial))
        {
            _nucleoDisponible = false;
            _plasmaInfinito = true;
            _ticksInfinito = 8 * 60;
            _mensaje = "Nucleo activado: plasma infinito por 8 segundos";
            _estadoMensaje = 150;
        }
        for (int i = _disparos.Count - 1; i >= 0; i--)
        {
            var shot = _disparos[i];
            shot.area.X += shot.velocidad;
            shot.vida--;
            if (shot.vida <= 0 || shot.area.Right < 0 || shot.area.Left > _escena.ClientSize.Width)
                _disparos.RemoveAt(i);
            else _disparos[i] = shot;
        }
        if (_plasmaInfinito && --_ticksInfinito <= 0) { _plasmaInfinito = false; _mensaje = "El nucleo especial se ha agotado"; _estadoMensaje = 120; }
        int portalX = _escena.ClientSize.Width - 72;
        if (_x + 35 >= portalX && _y + 45 >= _escena.ClientSize.Height - 210)
        {
            _mensaje = "Portal alcanzado. Siguiente dimension proximamente";
            _estadoMensaje = 120;
            _partidaActual.RealidadActual = "Umbral";
            _partidaActual.EstadoActual = "Portal alcanzado";
        }
        if (_estadoMensaje > 0) _estadoMensaje--;
        _escena.Invalidate();
    }

    private void PintarEscena(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.Clear(Color.FromArgb(9, 13, 27));
        int w = _escena.ClientSize.Width, h = _escena.ClientSize.Height;
        using var wall = new SolidBrush(Color.FromArgb(29, 25, 45));
        g.FillRectangle(wall, 0, 0, w, h - 45);
        PintarFondoCueva(g, w, h);

        foreach (var p in _plataformas) PintarPlataforma(g, p);
        foreach (var c in _celdas) PintarCelda(g, c);
        if (_nucleoDisponible) PintarNucleo(g, _nucleoEspecial);
        foreach (var shot in _disparos)
        {
            using var brush = new SolidBrush(shot.color);
            g.FillRectangle(brush, shot.area);
        }
        PintarPortal(g, w - 58, h - 205);
        PintarSoldado(g, _x, _y);
        PintarHud(g);
        if (_estadoMensaje > 0) PintarMensaje(g, _mensaje, w, h);
    }

    private static void PintarFondoCueva(Graphics g, int w, int h)
    {
        using var rock = new SolidBrush(Color.FromArgb(61, 48, 68));
        using var edge = new SolidBrush(Color.FromArgb(116, 82, 119));
        for (int x = 0; x < w; x += 34)
        {
            int roof = 30 + (int)(Math.Abs(Math.Sin(x * .027)) * 56);
            g.FillRectangle(rock, x, 0, 34, roof);
            g.FillRectangle(edge, x + 4, roof - 7, 9, 7);
            int sideHeight = 115 + (int)(Math.Abs(Math.Sin(x * .018)) * 170);
            g.FillRectangle(rock, x, h - sideHeight, 19, sideHeight);
            g.FillRectangle(rock, w - x - 19, h - sideHeight, 19, sideHeight);
        }
        using var glow = new SolidBrush(Color.FromArgb(24, 73, 125));
        g.FillEllipse(glow, w - 112, h - 260, 115, 245);
        using var speck = new SolidBrush(Color.FromArgb(146, 111, 151));
        for (int i = 0; i < 24; i++)
        {
            int px = (i * 79 + 31) % w, py = 90 + (i * 53) % Math.Max(1, h - 170);
            g.FillRectangle(speck, px, py, 4, 4);
        }
    }

    private static void PintarPlataforma(Graphics g, Rectangle p)
    {
        using var stone = new SolidBrush(Color.FromArgb(73, 57, 83));
        using var top = new SolidBrush(Color.FromArgb(150, 109, 158));
        using var shade = new SolidBrush(Color.FromArgb(35, 30, 50));
        g.FillRectangle(stone, p);
        g.FillRectangle(top, p.X, p.Y, p.Width, 7);
        for (int x = p.X + 8; x < p.Right - 5; x += 23) g.FillRectangle(shade, x, p.Y + 12, 12, Math.Max(3, p.Height - 14));
    }

    private static void PintarCelda(Graphics g, RectangleF r)
    {
        using var halo = new SolidBrush(Color.FromArgb(48, 33, 231, 255));
        using var crystal = new SolidBrush(Color.FromArgb(93, 239, 255));
        g.FillEllipse(halo, r.X - 8, r.Y - 8, r.Width + 16, r.Height + 16);
        PointF[] p = { new(r.X + r.Width / 2, r.Y), new(r.Right, r.Y + r.Height / 2), new(r.X + r.Width / 2, r.Bottom), new(r.X, r.Y + r.Height / 2) };
        g.FillPolygon(crystal, p);
    }

    private static void PintarNucleo(Graphics g, RectangleF r)
    {
        using var halo = new SolidBrush(Color.FromArgb(45, 255, 178, 53));
        using var core = new SolidBrush(Color.FromArgb(255, 201, 89));
        g.FillEllipse(halo, r.X - 10, r.Y - 10, r.Width + 20, r.Height + 20);
        g.FillRectangle(core, r.X + 7, r.Y, 16, r.Height);
        g.FillRectangle(core, r.X, r.Y + 7, r.Width, 16);
    }

    private void Disparar()
    {
        if (_plasmaSeleccionado && !_plasmaInfinito)
        {
            if (_energiaPlasma < 10)
            {
                _mensaje = "Plasma sin energia: busca una celda azul";
                _estadoMensaje = 100;
                return;
            }
            _energiaPlasma -= 10;
        }
        float direction = _mirandoDerecha ? 1 : -1;
        float startX = _mirandoDerecha ? _x + 43 : _x - 14;
        Color color = _plasmaSeleccionado ? Color.FromArgb(86, 232, 255) : Color.FromArgb(255, 230, 151);
        _disparos.Add((new RectangleF(startX, _y + 23, 18, 6), direction * (_plasmaSeleccionado ? 13 : 10), color, 42));
        _escena.Invalidate();
    }

    private static void PintarPortal(Graphics g, int x, int y)
    {
        using var aura = new SolidBrush(Color.FromArgb(43, 52, 180, 255));
        using var blue = new SolidBrush(Color.FromArgb(26, 155, 255));
        using var white = new Pen(Color.FromArgb(170, 230, 255), 4);
        g.FillEllipse(aura, x - 25, y - 16, 100, 225);
        g.FillEllipse(blue, x, y, 50, 195);
        g.DrawEllipse(white, x, y, 50, 195);
        using var glint = new SolidBrush(Color.FromArgb(210, 255, 255, 255));
        g.FillEllipse(glint, x + 11, y + 27, 8, 8);
        g.FillEllipse(glint, x + 31, y + 89, 6, 6);
        g.FillEllipse(glint, x + 15, y + 142, 7, 7);
    }

    private void PintarSoldado(Graphics g, float x, float y)
    {
        int px = (int)x, py = (int)y;
        using var armor = new SolidBrush(Color.FromArgb(54, 103, 119));
        using var armorLight = new SolidBrush(Color.FromArgb(112, 175, 178));
        using var dark = new SolidBrush(Color.FromArgb(25, 33, 49));
        using var visor = new SolidBrush(Color.FromArgb(92, 226, 255));
        using var red = new SolidBrush(Color.FromArgb(193, 84, 89));
        g.FillRectangle(dark, px + 8, py + 34, 22, 11);
        g.FillRectangle(armor, px + 7, py + 15, 23, 23);
        g.FillRectangle(armorLight, px + 8, py + 17, 7, 15);
        g.FillRectangle(dark, px + 9, py + 37, 7, 9);
        g.FillRectangle(dark, px + 22, py + 37, 7, 9);
        g.FillRectangle(red, px + 8, py + 3, 21, 16);
        g.FillRectangle(dark, px + 5, py + 6, 5, 11);
        g.FillRectangle(visor, px + (_mirandoDerecha ? 21 : 9), py + 8, 8, 4);
        if (_mirandoDerecha) g.FillRectangle(dark, px + 27, py + 21, 19, 5);
        else g.FillRectangle(dark, px - 7, py + 21, 19, 5);
        if (_plasmaSeleccionado)
        {
            using var plasma = new SolidBrush(Color.FromArgb(80, 223, 255));
            g.FillRectangle(plasma, _mirandoDerecha ? px + 41 : px - 10, py + 19, 7, 9);
        }
    }

    private void PintarHud(Graphics g)
    {
        using var panel = new SolidBrush(Color.FromArgb(220, 7, 13, 29));
        using var white = new SolidBrush(Color.White);
        using var bar = new SolidBrush(Color.FromArgb(36, 46, 65));
        using var energy = new SolidBrush(Color.FromArgb(62, 215, 255));
        using var titleFont = new Font("Segoe UI", 10, FontStyle.Bold);
        using var bodyFont = new Font("Segoe UI", 9, FontStyle.Bold);
        using var smallFont = new Font("Segoe UI", 8, FontStyle.Bold);
        g.FillRectangle(panel, 12, 12, 405, 82);
        g.DrawString($"EXPLORADOR: {_partidaActual.NombreJugador}", titleFont, white, 24, 19);
        g.DrawString(_plasmaSeleccionado ? "ARMA: PLASMA" : "ARMA: RIFLE (INFINITO)", bodyFont, white, 24, 43);
        g.FillRectangle(bar, 24, 67, 220, 13);
        float fraction = _plasmaInfinito ? 1 : Math.Clamp(_energiaPlasma / (float)_energiaMaxima, 0, 1);
        g.FillRectangle(energy, 24, 67, (int)(220 * fraction), 13);
        g.DrawString(_plasmaInfinito ? "PLASMA INFINITO" : $"PLASMA {_energiaPlasma}/{_energiaMaxima}", smallFont, white, 254, 64);
        g.DrawString($"CELDAS: {_fragmentos}", bodyFont, white, 24, 80);
    }

    private static void PintarMensaje(Graphics g, string texto, int w, int h)
    {
        using var box = new SolidBrush(Color.FromArgb(220, 9, 18, 38));
        using var pen = new Pen(Color.FromArgb(62, 203, 255), 2);
        var rect = new Rectangle(w / 2 - 230, h - 110, 460, 45);
        g.FillRectangle(box, rect); g.DrawRectangle(pen, rect);
        using var font = new Font("Segoe UI", 10, FontStyle.Bold);
        using var brush = new SolidBrush(Color.White);
        var size = g.MeasureString(texto, font);
        g.DrawString(texto, font, brush, rect.X + (rect.Width - size.Width) / 2, rect.Y + 12);
    }

    private void GuardarPartida()
    {
        try
        {
            _partidaActual.Energia = _energiaPlasma;
            _partidaActual.FragmentosIRIS = _fragmentos;
            bool ok = _bd.ActualizarPartida(_partidaActual.IdPartida, _partidaActual.NombreJugador,
                _partidaActual.Nivel, _partidaActual.Puntuacion, _partidaActual.EstadoActual,
                _partidaActual.Vida, _partidaActual.Energia, _partidaActual.Estabilidad,
                _partidaActual.NivelPeligro, _partidaActual.Escudo, _partidaActual.FragmentosIRIS,
                _partidaActual.ProtocoloDescubierto, _partidaActual.RealidadActual, _partidaActual.IndiceMision);
            MessageBox.Show(ok ? "Progreso guardado." : "No se encontro la partida.", "NEXUS");
        }
        catch (Exception ex) { MessageBox.Show("Error al guardar:\n" + ex.Message, "NEXUS"); }
        _escena.Focus();
    }

    // El archivo Designer aún conserva los eventos del formulario anterior.
    // Se mantienen estos métodos para que el proyecto compile mientras el
    // prototipo usa su propio panel de juego.
    private void btnExplorar_Click(object? sender, EventArgs e) => _escena.Focus();
    private void btnGuardar_Click(object? sender, EventArgs e) => GuardarPartida();
    private void btnVolver_Click(object? sender, EventArgs e) => Close();
}
