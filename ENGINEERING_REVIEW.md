# Engineering Review — NEXUS

## Misión 01 — Technical Assessment

### 1. Lógica de programación (variables, condicionales o ciclos)
* **Ubicación:** `Program.cs` (`ExplorarRealidad`, `EvaluarAutorizacion`, `VerificarCondicionCritica`, `ManejarColapsoDimensional`)
* **Código:**
  ```csharp
  if (e.Energia < Explorador.ENERGIA_MIN_EXPLORAR)
  {
      EscribirColor($"⚠ Energía insuficiente. Necesitas al menos {Explorador.ENERGIA_MIN_EXPLORAR} de energía para explorar.", ConsoleColor.Yellow);
      return;
  }

  if (e.Energia >= 70 && e.Estabilidad >= 70)
  {
      EscribirColor("La sincronía con la realidad es excelente. Exploración óptima.", ConsoleColor.Green);
      e.AjustarPeligro(-5);
  }
  else if (e.Energia < 30 || e.Estabilidad < 30)
  {
      e.AjustarPeligro(e.Estabilidad < Explorador.ESTABILIDAD_CRITICA ? 20 : 10);
  }

private readonly List<Objeto> objetos = new List<Objeto>();
public int Total { get { return objetos.Sum(o => o.Cantidad); } }

char[,] mapa = new char[filas, columnas];


abstract class Personaje
{
    public virtual int RecibirDano(int dano) { ... }
    public abstract string Describir();
    public abstract string Reaccionar(Explorador cadete);
}

class Robot : Personaje
{
    public override int RecibirDano(int dano)
    {
        if (!Analizado) dano = dano * 6 / 10;
        return base.RecibirDano(dano);
    }
}


private readonly string _cadenaConexion =
    "Server=DEYMAR\\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(_cadenaConexion);
using var cmd = new SqlCommand(query, conn);
