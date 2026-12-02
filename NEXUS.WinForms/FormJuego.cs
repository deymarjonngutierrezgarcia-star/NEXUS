using System;
using System.Windows.Forms;
using Misión_2_Nexus_V2._0;

namespace NEXUS.WinForms
{
    public partial class FormJuego : Form
    {
        private readonly ConexionBD _bd = new ConexionBD();
        private PartidaGuardada _partidaActual;

        public FormJuego(PartidaGuardada partida)
        {
            InitializeComponent();
            _partidaActual = partida ?? throw new ArgumentNullException(nameof(partida));
            ActualizarPantalla();
        }

        private void ActualizarPantalla()
        {
            rtbLog.Text =
                $"Partida #{_partidaActual.IdPartida} - {_partidaActual.NombreJugador}\n" +
                $"Realidad: {_partidaActual.RealidadActual} | Estado: {_partidaActual.EstadoActual}\n" +
                $"Nivel: {_partidaActual.Nivel} | Puntuación: {_partidaActual.Puntuacion}\n" +
                $"Vida: {_partidaActual.Vida} | Energía: {_partidaActual.Energia} | Estabilidad: {_partidaActual.Estabilidad}\n" +
                $"Peligro: {_partidaActual.NivelPeligro} | Escudo: {_partidaActual.Escudo} | Fragmentos IRIS: {_partidaActual.FragmentosIRIS}";
        }

        private void btnExplorar_Click(object sender, EventArgs e)
        {
            if (_partidaActual.Energia < 15)
            {
                MessageBox.Show("No tienes suficiente energía para explorar.", "NEXUS");
                return;
            }

            _partidaActual.Energia = Math.Max(0, _partidaActual.Energia - 15);
            _partidaActual.Puntuacion += 25;
            _partidaActual.EstadoActual = "Explorando";

            if (_partidaActual.Puntuacion >= _partidaActual.Nivel * 100)
            {
                _partidaActual.Nivel++;
            }

            ActualizarPantalla();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                bool ok = _bd.ActualizarPartida(
                    _partidaActual.IdPartida,
                    _partidaActual.NombreJugador,
                    _partidaActual.Nivel,
                    _partidaActual.Puntuacion,
                    _partidaActual.EstadoActual,
                    _partidaActual.Vida,
                    _partidaActual.Energia,
                    _partidaActual.Estabilidad,
                    _partidaActual.NivelPeligro,
                    _partidaActual.Escudo,
                    _partidaActual.FragmentosIRIS,
                    _partidaActual.ProtocoloDescubierto,
                    _partidaActual.RealidadActual,
                    _partidaActual.IndiceMision);

                MessageBox.Show(
                    ok ? "Progreso guardado en SQL Server." : "No se encontró la partida para actualizar.",
                    "NEXUS");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar:\n" + ex.Message, "NEXUS");
            }
        }

        private void btnVolver_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}