# NEXUS: El Umbral de Fuego

Videojuego 2D de acción y plataformas para Windows, desarrollado en C# con Windows Forms.

## Ejecutar

1. Abre `NEXUS.slnx` en Visual Studio 2026.
2. `NEXUS-2D` ya está configurado como proyecto de inicio.
3. Ejecuta con **F5**.

También puedes compilar desde una terminal con .NET 10 SDK:

```powershell
dotnet run --project .\NEXUS-2D\NEXUS-2D.csproj
```

SQL Server es opcional. Si está disponible, el juego lo usa para perfiles y partidas; si no, guarda en `%LOCALAPPDATA%\NEXUS\save.json`.

## Juego

- Tres robots: Bastión (defensa), Fulgor (plasma) y Vértice (velocidad).
- Tres sectores con jefes: Puerto del Umbral / Abisario, Bastión en Llamas / Brasa Roja y Fosa Nocturna / Nocturna.
- Plataformas, enemigos, trampas, cristales, checkpoints, portales, ataques de jefe, dificultad y continuación de partida.
- Música original sintetizada en C#: ambiente en la portada y pista de combate en partida.
- Portada animada con los tres robots y las tres bestias.

## Controles

| Acción | Teclas |
|---|---|
| Mover | A/D o flechas |
| Saltar | Espacio, W o flecha arriba |
| Ataque y habilidad del robot | J o X |
| Silenciar/activar música | M |
| Guardar | F5 |
| Reiniciar después de ganar o perder | R |
| Salir/volver al menú | Esc |

En el menú: **C** cambia de robot, **flecha izquierda/derecha** cambia de sector, **V** cambia la dificultad y **Enter** inicia el combate.

## Carpetas

- `src/Game/`: movimiento, combate, enemigos, jefes y sectores.
- `src/UI/`: portada, menú y controles.
- `src/Audio/`: música generada en tiempo de ejecución.
- `src/Data/` y `src/Database/`: guardado SQL con alternativa local.
- `assets/`: portada, robots, bestias, escenarios y sonidos visuales.
