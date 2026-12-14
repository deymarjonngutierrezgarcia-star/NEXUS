# NEXUS: EL UMBRAL DE FUEGO

Juego 2D para Windows hecho en C# con Windows Forms. La escena, portada, robots, bestias, escenarios, efectos visuales, interfaz y lógica de combate se dibujan y ejecutan desde `NexusGame2D.cs`. Las pistas de audio se guardan en `Assets/Music` y se reproducen con NAudio.Vorbis.

## Abrir e iniciar desde Visual Studio

1. Abre `Misión 2 Nexus V2.0.slnx` en Visual Studio 2022 con el SDK de .NET 10 instalado.
2. Espera a que Visual Studio restaure los paquetes NuGet.
3. En la barra superior, selecciona `Misión 2 Nexus V2.0` como proyecto de inicio.
4. Pulsa el botón verde **Iniciar** o `F5`. Para ejecutar sin depurador, usa `Ctrl+F5`.

El proyecto conserva el `Program.cs` original; el punto de entrada de esta versión 2D es `Nexus2D.Bootstrap` en `NexusGame2D.cs`.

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

Los menús se controlan con el ratón. El juego incluye selección de tres robots, campaña de tres zonas con tres jefes consecutivos, barras de vida, combate, habilidades, anclas, reparaciones, pausa, bestiario, controles, ajustes musicales y guardado local. Cada bestia mira y persigue al robot, salta, lanza bolas de fuego a distancia y usa sus garras en combate cercano.

## Música

En **Ajustes / Música** se puede escoger una de las tres pistas; la selección cambia la música inmediatamente, se mantiene al volver a la portada y se guarda para la siguiente sesión. El interruptor permite silenciarla. Las pistas se reproducen durante la portada y la partida.

Consulta [`Assets/Music/ATTRIBUTION.md`](Assets/Music/ATTRIBUTION.md) para los créditos y las licencias de cada pista. El proyecto incluye las canciones para que estén disponibles al clonar el repositorio.
