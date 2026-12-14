# NEXUS: EL UMBRAL DE FUEGO

Juego 2D para Windows hecho en C# con Windows Forms. La portada, robots, bestias, escenarios, efectos, interfaz y lógica de combate se dibujan y ejecutan desde `NexusGame2D.cs`. Las pistas están en `Assets/Music` y se reproducen con NAudio.Vorbis.

## Abrir e iniciar desde Visual Studio

La solución raíz `NEXUS.slnx` abre este proyecto como inicio predeterminado. También puedes abrir `Misión 2 Nexus V2.0.slnx` desde esta carpeta. En Visual Studio 2022, espera a que se restauren los paquetes NuGet y pulsa **F5** o **Iniciar**. Requiere el SDK de .NET 10.

Desde PowerShell, estando en la carpeta raíz del repositorio:

```powershell
dotnet run --project ".\Misión 2 Nexus V2.0\Misión 2 Nexus V2.0.csproj"
```

## Controles

| Acción | Teclas |
| --- | --- |
| Moverse y explorar | A/D o flechas |
| Saltar | Espacio, W o flecha arriba |
| Ataque principal | J o X |
| Técnica especial | K o C |
| Mantener escudo | L o Mayús |
| Recuperar energía | E o F |
| Pausar / volver | Esc |

Los menús se controlan con el ratón. Hay tres robots seleccionables, campaña de tres zonas y tres jefes consecutivos. Cada bestia mira y persigue al robot, salta, lanza bolas de fuego y ataca con sus garras.

## Música

En **Ajustes / Música** se elige una de las tres pistas; la selección cambia al instante, continúa entre portada y partida y se guarda para la siguiente sesión. También se puede silenciar. Créditos y licencias: [`Assets/Music/ATTRIBUTION.md`](Assets/Music/ATTRIBUTION.md).
