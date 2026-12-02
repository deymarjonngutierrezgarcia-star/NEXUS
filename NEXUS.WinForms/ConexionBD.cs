using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace Misión_2_Nexus_V2._0
{
    public class PartidaGuardada
    {
        public int IdPartida { get; set; }
        public string NombreJugador { get; set; } = string.Empty;
        public int Nivel { get; set; }
        public int Puntuacion { get; set; }
        public string EstadoActual { get; set; } = string.Empty;
        public DateTime FechaGuardado { get; set; }

        public int Vida { get; set; } = 100;
        public int Energia { get; set; } = 100;
        public int Estabilidad { get; set; } = 100;
        public int NivelPeligro { get; set; }
        public int Escudo { get; set; }
        public int FragmentosIRIS { get; set; }
        public bool ProtocoloDescubierto { get; set; }
        public string RealidadActual { get; set; } = "Base";
        public int IndiceMision { get; set; }
    }

    public class ConexionBD
    {
        private readonly string _cadenaConexion =
            "Server=DEYMAR\\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;";

        private static string AjustarTexto(string? valor, int maxLen, string porDefecto)
        {
            string limpio = string.IsNullOrWhiteSpace(valor) ? porDefecto : valor.Trim();
            return limpio.Length <= maxLen ? limpio : limpio.Substring(0, maxLen);
        }

        public int GuardarPartida(
            string nombreJugador,
            int nivel,
            int puntuacion,
            string estadoActual,
            int vida = 100,
            int energia = 100,
            int estabilidad = 100,
            int nivelPeligro = 0,
            int escudo = 0,
            int fragmentosIRIS = 0,
            bool protocoloDescubierto = false,
            string realidadActual = "Base",
            int indiceMision = 0)
        {
            string jugador = AjustarTexto(nombreJugador, 50, "Explorador");
            string estado = AjustarTexto(estadoActual, 30, "En curso");
            string realidad = AjustarTexto(realidadActual, 60, "Base");

            const string query = @"
                INSERT INTO dbo.Partidas (
                    NombreJugador, Nivel, Puntuacion, EstadoActual, FechaGuardado,
                    Vida, Energia, Estabilidad, NivelPeligro, Escudo,
                    FragmentosIRIS, ProtocoloDescubierto, RealidadActual, IndiceMision
                )
                OUTPUT INSERTED.IdPartida
                VALUES (
                    @NombreJugador, @Nivel, @Puntuacion, @EstadoActual, GETDATE(),
                    @Vida, @Energia, @Estabilidad, @NivelPeligro, @Escudo,
                    @FragmentosIRIS, @ProtocoloDescubierto, @RealidadActual, @IndiceMision
                );";

            using var conn = new SqlConnection(_cadenaConexion);
            using var cmd = new SqlCommand(query, conn);

            AgregarParametrosCompletos(cmd, jugador, nivel, puntuacion, estado, vida, energia,
                estabilidad, nivelPeligro, escudo, fragmentosIRIS, protocoloDescubierto, realidad, indiceMision);

            conn.Open();
            object? result = cmd.ExecuteScalar();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public bool ActualizarPartida(
            int idPartida,
            string nombreJugador,
            int nivel,
            int puntuacion,
            string estadoActual,
            int vida,
            int energia,
            int estabilidad,
            int nivelPeligro,
            int escudo,
            int fragmentosIRIS,
            bool protocoloDescubierto,
            string realidadActual,
            int indiceMision)
        {
            if (idPartida <= 0) return false;

            string jugador = AjustarTexto(nombreJugador, 50, "Explorador");
            string estado = AjustarTexto(estadoActual, 30, "En curso");
            string realidad = AjustarTexto(realidadActual, 60, "Base");

            const string query = @"
                UPDATE dbo.Partidas
                SET NombreJugador = @NombreJugador,
                    Nivel = @Nivel,
                    Puntuacion = @Puntuacion,
                    EstadoActual = @EstadoActual,
                    FechaGuardado = GETDATE(),
                    Vida = @Vida,
                    Energia = @Energia,
                    Estabilidad = @Estabilidad,
                    NivelPeligro = @NivelPeligro,
                    Escudo = @Escudo,
                    FragmentosIRIS = @FragmentosIRIS,
                    ProtocoloDescubierto = @ProtocoloDescubierto,
                    RealidadActual = @RealidadActual,
                    IndiceMision = @IndiceMision
                WHERE IdPartida = @IdPartida;";

            using var conn = new SqlConnection(_cadenaConexion);
            using var cmd = new SqlCommand(query, conn);

            cmd.Parameters.Add("@IdPartida", SqlDbType.Int).Value = idPartida;
            AgregarParametrosCompletos(cmd, jugador, nivel, puntuacion, estado, vida, energia,
                estabilidad, nivelPeligro, escudo, fragmentosIRIS, protocoloDescubierto, realidad, indiceMision);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public PartidaGuardada? ObtenerPartidaPorId(int idPartida)
        {
            if (idPartida <= 0) return null;

            const string query = @"
                SELECT IdPartida, NombreJugador, Nivel, Puntuacion, EstadoActual, FechaGuardado,
                       Vida, Energia, Estabilidad, NivelPeligro, Escudo,
                       FragmentosIRIS, ProtocoloDescubierto, RealidadActual, IndiceMision
                FROM dbo.Partidas
                WHERE IdPartida = @IdPartida;";

            using var conn = new SqlConnection(_cadenaConexion);
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@IdPartida", SqlDbType.Int).Value = idPartida;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return LeerPartida(reader);

            return null;
        }

        public List<PartidaGuardada> ObtenerPartidas()
        {
            var lista = new List<PartidaGuardada>();
            const string query = @"
                SELECT IdPartida, NombreJugador, Nivel, Puntuacion, EstadoActual, FechaGuardado,
                       Vida, Energia, Estabilidad, NivelPeligro, Escudo,
                       FragmentosIRIS, ProtocoloDescubierto, RealidadActual, IndiceMision
                FROM dbo.Partidas
                ORDER BY IdPartida DESC;";

            using var conn = new SqlConnection(_cadenaConexion);
            using var cmd = new SqlCommand(query, conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                lista.Add(LeerPartida(reader));

            return lista;
        }

        public bool EliminarPartida(int idPartida)
        {
            if (idPartida <= 0) return false;

            const string query = "DELETE FROM dbo.Partidas WHERE IdPartida = @IdPartida;";
            using var conn = new SqlConnection(_cadenaConexion);
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@IdPartida", SqlDbType.Int).Value = idPartida;

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        private static void AgregarParametrosCompletos(
            SqlCommand cmd,
            string jugador,
            int nivel,
            int puntuacion,
            string estado,
            int vida,
            int energia,
            int estabilidad,
            int nivelPeligro,
            int escudo,
            int fragmentosIRIS,
            bool protocoloDescubierto,
            string realidad,
            int indiceMision)
        {
            cmd.Parameters.Add("@NombreJugador", SqlDbType.NVarChar, 50).Value = jugador;
            cmd.Parameters.Add("@Nivel", SqlDbType.Int).Value = nivel < 1 ? 1 : nivel;
            cmd.Parameters.Add("@Puntuacion", SqlDbType.Int).Value = puntuacion < 0 ? 0 : puntuacion;
            cmd.Parameters.Add("@EstadoActual", SqlDbType.NVarChar, 30).Value = estado;
            cmd.Parameters.Add("@Vida", SqlDbType.Int).Value = vida;
            cmd.Parameters.Add("@Energia", SqlDbType.Int).Value = energia;
            cmd.Parameters.Add("@Estabilidad", SqlDbType.Int).Value = estabilidad;
            cmd.Parameters.Add("@NivelPeligro", SqlDbType.Int).Value = nivelPeligro;
            cmd.Parameters.Add("@Escudo", SqlDbType.Int).Value = escudo;
            cmd.Parameters.Add("@FragmentosIRIS", SqlDbType.Int).Value = fragmentosIRIS;
            cmd.Parameters.Add("@ProtocoloDescubierto", SqlDbType.Bit).Value = protocoloDescubierto;
            cmd.Parameters.Add("@RealidadActual", SqlDbType.NVarChar, 60).Value = realidad;
            cmd.Parameters.Add("@IndiceMision", SqlDbType.Int).Value = indiceMision;
        }

        private static PartidaGuardada LeerPartida(SqlDataReader reader)
        {
            return new PartidaGuardada
            {
                IdPartida = reader.GetInt32(0),
                NombreJugador = reader.GetString(1),
                Nivel = reader.GetInt32(2),
                Puntuacion = reader.GetInt32(3),
                EstadoActual = reader.GetString(4),
                FechaGuardado = reader.GetDateTime(5),
                Vida = reader.GetInt32(6),
                Energia = reader.GetInt32(7),
                Estabilidad = reader.GetInt32(8),
                NivelPeligro = reader.GetInt32(9),
                Escudo = reader.GetInt32(10),
                FragmentosIRIS = reader.GetInt32(11),
                ProtocoloDescubierto = reader.GetBoolean(12),
                RealidadActual = reader.GetString(13),
                IndiceMision = reader.GetInt32(14)
            };
        }
    }
}